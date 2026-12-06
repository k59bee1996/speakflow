using System.Data.Common;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Speakflow.Api.Content;
using Speakflow.Data;

namespace Speakflow.Tests;

[TestClass]
public sealed class ContentSeederTests
{
    [TestMethod]
    public async Task RepeatFormattingChangesStageEditsAndOmittedFilesKeepLessonVersions()
    {
        var writes = new ContentWriteProbe();
        await using var store = await PortableSeedStore.OpenAsync(writes);
        using var fixture = CreateFixture();

        Assert.AreEqual(new SeedSummary(2, 2, 0, 0), await store.Seeder.SeedAsync(Validate(fixture)));
        var initial = await store.ReadLessonsAsync();
        Assert.AreEqual(2, initial.Length);
        Assert.IsTrue(initial.All(row => row.ContentVersion == 1));

        writes.Commands.Clear();
        Assert.AreEqual(new SeedSummary(2, 0, 0, 2), await store.Seeder.SeedAsync(Validate(fixture)));
        Assert.IsEmpty(writes.Commands);

        fixture.WriteRaw("L001.json", LessonContentFixtures.Lesson().ToJsonString()
            .Replace("\"number\":1", "\"number\":1.0").Replace("\"Goal\"", "\"G\\u006fal\""));
        Assert.AreEqual(new SeedSummary(2, 0, 0, 2), await store.Seeder.SeedAsync(Validate(fixture)));
        Assert.IsEmpty(writes.Commands);

        var stage = LessonContentFixtures.Stage();
        stage["goal"] = "New stage goal";
        fixture.WriteStages(stage);
        Assert.AreEqual(new SeedSummary(2, 0, 0, 2), await store.Seeder.SeedAsync(Validate(fixture)));
        Assert.HasCount(1, writes.Commands);
        StringAssert.Contains(writes.Commands.Single(), "Stages");
        CollectionAssert.AreEqual(initial, await store.ReadLessonsAsync());

        writes.Commands.Clear();
        var lesson = LessonContentFixtures.Lesson();
        lesson["shadowing"]![1]!["text"] = "An edited sentence";
        fixture.WriteLesson(1, lesson);
        File.Delete(Path.Combine(fixture.DirectoryPath, "L002.json"));
        Assert.AreEqual(new SeedSummary(1, 0, 1, 0), await store.Seeder.SeedAsync(Validate(fixture)));
        Assert.HasCount(1, writes.Commands);
        var changed = await store.ReadLessonsAsync();
        Assert.AreEqual(initial[0].Id, changed[0].Id);
        Assert.AreEqual(2, changed[0].ContentVersion);
        Assert.AreNotEqual(initial[0].Hash, changed[0].Hash);
        Assert.AreEqual(initial[1], changed[1]);

        var words = lesson["journal"]!.AsArray();
        var first = words[0]!;
        words.RemoveAt(0);
        words.Add(first);
        fixture.WriteLesson(1, lesson);
        Assert.AreEqual(new SeedSummary(1, 0, 1, 0), await store.Seeder.SeedAsync(Validate(fixture)));
        Assert.AreEqual(3, (await store.ReadLessonsAsync())[0].ContentVersion);
    }

    [TestMethod]
    public async Task InvalidBatchDoesNotResolveDatabaseOrWriteAndDatabaseFailureRollsBack()
    {
        var writes = new ContentWriteProbe();
        await using var store = await PortableSeedStore.OpenAsync(writes);
        using var fixture = CreateFixture();
        var invalid = LessonContentFixtures.Lesson(2);
        invalid["goal"] = "{{unknown}}";
        fixture.WriteLesson(2, invalid);

        Assert.IsFalse(ContentCommand.TryValidate(["seed-content", "--content-root", fixture.DirectoryPath],
            TextWriter.Null, TextWriter.Null, out var rejected));
        Assert.IsNull(rejected);
        Assert.IsEmpty(writes.Commands);

        fixture.WriteLesson(2);
        await using var db = store.Services.CreateAsyncScope();
        var context = db.ServiceProvider.GetRequiredService<SpeakflowDbContext>();
        await context.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER FailLesson BEFORE INSERT ON Lessons WHEN new.Number = 2
            BEGIN SELECT RAISE(ABORT, 'deliberate test failure'); END;
            """);
        await Assert.ThrowsExactlyAsync<DbUpdateException>(() => store.Seeder.SeedAsync(Validate(fixture)));
        Assert.IsTrue(writes.Commands.First().Contains("Stages", StringComparison.Ordinal));
        Assert.IsTrue(writes.Commands.Any(command => command.Contains("Lessons", StringComparison.Ordinal)));
        Assert.IsEmpty(await store.ReadLessonsAsync());
        Assert.AreEqual(0, await context.Stages.CountAsync());
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task CommitFaultReloadsInFreshContextAndKeepsOneVersionAdvance(bool afterCommit)
    {
        var fault = new SeedCommitFault();
        var writes = new ContentWriteProbe();
        await using var store = await PortableSeedStore.OpenAsync(writes, fault);
        using var fixture = CreateFixture();
        await store.Seeder.SeedAsync(Validate(fixture));

        var changed = LessonContentFixtures.Lesson();
        changed["goal"] = "Changed goal";
        fixture.WriteLesson(1, changed);
        writes.Commands.Clear();
        fault.Arm(afterCommit);
        var result = await store.Seeder.SeedAsync(Validate(fixture));

        Assert.AreEqual(new SeedSummary(2, 0, 1, 1), result);
        Assert.HasCount(afterCommit ? 1 : 2, writes.Commands);
        Assert.AreEqual(2, (await store.ReadLessonsAsync())[0].ContentVersion);
        Assert.AreEqual(1, (await store.ReadLessonsAsync())[1].ContentVersion);
        Assert.AreNotEqual(fault.OriginalContext, fault.RecoveryContext);
        Assert.IsNotNull(fault.RecoveryContext);
    }

    [TestMethod]
    public async Task VerifiedNonTransientLostAcknowledgementReturnsOriginalCounts()
    {
        var fault = new SeedCommitFault();
        await using var store = await PortableSeedStore.OpenAsync(new ContentWriteProbe(), fault);
        using var fixture = CreateFixture();
        fault.Arm(afterCommit: true, transient: false);

        Assert.AreEqual(new SeedSummary(2, 2, 0, 0), await store.Seeder.SeedAsync(Validate(fixture)));
        Assert.HasCount(2, await store.ReadLessonsAsync());
        Assert.AreNotEqual(fault.OriginalContext, fault.RecoveryContext);
        Assert.IsNotNull(fault.RecoveryContext);
    }

    [TestMethod]
    public async Task DivergentStateAfterUncertainCommitFailsWithoutOverwritingAnotherWriter()
    {
        var fault = new SeedCommitFault();
        await using var store = await PortableSeedStore.OpenAsync(new ContentWriteProbe(), fault);
        using var fixture = CreateFixture();
        fault.Arm(afterCommit: true, transient: false, diverge: true);

        await Assert.ThrowsExactlyAsync<ContentCommitUncertainException>(() => store.Seeder.SeedAsync(Validate(fixture)));
        Assert.AreEqual(2, (await store.ReadLessonsAsync())[0].ContentVersion);
        Assert.HasCount(2, await store.ReadLessonsAsync());
    }

    internal static LessonContentFixtures CreateFixture()
    {
        var fixture = new LessonContentFixtures();
        fixture.WriteStages(LessonContentFixtures.Stage());
        fixture.WriteLesson(1);
        fixture.WriteLesson(2);
        return fixture;
    }

    internal static ValidatedContentSet Validate(LessonContentFixtures fixture)
    {
        var result = LessonContentValidator.Validate(fixture.DirectoryPath);
        Assert.IsTrue(result.IsValid, string.Join(Environment.NewLine, result.Diagnostics));
        return result.Content!;
    }

    private sealed class PortableSeedStore(SqliteConnection connection, ServiceProvider services) : IAsyncDisposable
    {
        public ServiceProvider Services => services;
        public ContentSeeder Seeder => new(services.GetRequiredService<IServiceScopeFactory>());

        public static async Task<PortableSeedStore> OpenAsync(ContentWriteProbe writes, SeedCommitFault? fault = null)
        {
            var connection = new SqliteConnection("Data Source=:memory:");
            await connection.OpenAsync();
            var services = new ServiceCollection().AddDbContext<SpeakflowDbContext>(options =>
            {
                options.UseSqlite(connection).ReplaceService<IModelCustomizer, SqliteTestModel>().AddInterceptors(writes);
                if (fault is not null)
                    options.ReplaceService<IExecutionStrategyFactory, SeedFaultExecutionStrategyFactory>().AddInterceptors(fault);
            }).BuildServiceProvider();
            var store = new PortableSeedStore(connection, services);
            try
            {
                await using var scope = services.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<SpeakflowDbContext>();
                await db.Database.EnsureCreatedAsync();
                return store;
            }
            catch
            {
                await store.DisposeAsync();
                throw;
            }
        }

        public async Task<StoredLesson[]> ReadLessonsAsync()
        {
            await using var scope = services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<SpeakflowDbContext>();
            return await db.Lessons.AsNoTracking().OrderBy(l => l.Number)
                .Select(l => new StoredLesson(l.Id, l.ContentVersion, l.ContentHash, l.ContentJson)).ToArrayAsync();
        }

        public async ValueTask DisposeAsync()
        {
            await services.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    private sealed record StoredLesson(Guid Id, int ContentVersion, string Hash, string Json);
}

internal sealed class ContentWriteProbe : DbCommandInterceptor
{
    public List<string> Commands { get; } = [];

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command,
        CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
    {
        RecordWrite(command);
        return ValueTask.FromResult(result);
    }

    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command,
        CommandEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        RecordWrite(command);
        return ValueTask.FromResult(result);
    }

    private void RecordWrite(DbCommand command)
    {
        if (command.CommandText.Split('\n').Any(line =>
        {
            var text = line.TrimStart();
            return (text.StartsWith("INSERT ", StringComparison.OrdinalIgnoreCase)
                    || text.StartsWith("UPDATE ", StringComparison.OrdinalIgnoreCase)
                    || text.StartsWith("DELETE ", StringComparison.OrdinalIgnoreCase)
                    || text.StartsWith("MERGE ", StringComparison.OrdinalIgnoreCase))
                && (text.Contains("Stages", StringComparison.Ordinal) || text.Contains("Lessons", StringComparison.Ordinal));
        }))
            Commands.Add(command.CommandText);
    }
}

internal sealed class SeedCommitFault : DbTransactionInterceptor
{
    private bool armed;
    private bool afterCommit;
    private bool transient;
    private bool diverge;
    public Guid? OriginalContext { get; private set; }
    public Guid? RecoveryContext { get; private set; }

    public void Arm(bool afterCommit, bool transient = true, bool diverge = false)
    {
        armed = true;
        this.afterCommit = afterCommit;
        this.transient = transient;
        this.diverge = diverge;
    }

    public override ValueTask<DbTransaction> TransactionStartedAsync(DbConnection connection,
        TransactionEndEventData eventData, DbTransaction result, CancellationToken cancellationToken = default)
    {
        if (OriginalContext is not null)
            RecoveryContext = eventData.Context!.ContextId.InstanceId;
        return ValueTask.FromResult(result);
    }

    public override ValueTask<InterceptionResult> TransactionCommittingAsync(DbTransaction transaction,
        TransactionEventData eventData, InterceptionResult result, CancellationToken cancellationToken = default)
    {
        if (armed && !afterCommit)
            Fault(eventData);
        return ValueTask.FromResult(result);
    }

    public override async Task TransactionCommittedAsync(DbTransaction transaction, TransactionEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        if (!armed || !afterCommit)
            return;
        if (diverge)
        {
            // Simulate another writer after the actual provider commit and before verification.
            await using var command = eventData.Context!.Database.GetDbConnection().CreateCommand();
            command.CommandText = "UPDATE Lessons SET ContentVersion = ContentVersion + 1 WHERE Number = 1";
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        Fault(eventData);
    }

    private void Fault(TransactionEventData eventData)
    {
        armed = false;
        OriginalContext = eventData.Context!.ContextId.InstanceId;
        if (transient)
            throw new SeedTransientFault();
        throw new IOException("Simulated non-transient loss of commit acknowledgement.");
    }
}

internal sealed class SeedTransientFault : Exception;

internal sealed class SeedFaultExecutionStrategyFactory(ExecutionStrategyDependencies dependencies) : IExecutionStrategyFactory
{
    public IExecutionStrategy Create() => new Strategy(dependencies);

    private sealed class Strategy(ExecutionStrategyDependencies dependencies)
        : ExecutionStrategy(dependencies, maxRetryCount: 1, maxRetryDelay: TimeSpan.Zero)
    {
        protected override bool ShouldRetryOn(Exception exception) => exception is SeedTransientFault;
    }
}
