using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Speakflow.Api.Content;
using Speakflow.Data;
using Speakflow.Data.Entities;

namespace Speakflow.Tests;

[TestClass]
[TestCategory("SqlServer")]
[DoNotParallelize]
public sealed class LessonSqlServerTests
{
    private const string OldMigration = "20261103153820_RollingLoginFailureWindow";

    [TestMethod]
    public async Task EmptyDatabaseMigratesAndSeedCommandReportsCountsWithoutUnchangedDml()
    {
        var writes = new ContentWriteProbe();
        await using var store = SqlTestStore.Create(writes);
        await using var scope = store.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SpeakflowDbContext>();
        await db.Database.MigrateAsync();
        Assert.IsEmpty(await db.Database.GetPendingMigrationsAsync());
        Assert.IsFalse(db.Database.HasPendingModelChanges());

        using var paths = ContentSeederTests.CreateFixture();
        var content = ContentSeederTests.Validate(paths);
        using var output = new StringWriter();
        using var error = new StringWriter();
        Assert.AreEqual(0, await ContentCommand.SeedAsync(store.Services, content, output, error), error.ToString());
        StringAssert.Contains(output.ToString(), "Processed 2 lesson files; Inserted 2; Updated 0; Unchanged 0");
        Assert.HasCount(2, await db.Lessons.AsNoTracking().ToArrayAsync());
        Assert.IsTrue(await db.Lessons.AllAsync(lesson => lesson.ContentVersion == 1));

        writes.Commands.Clear();
        output.GetStringBuilder().Clear();
        Assert.AreEqual(0, await ContentCommand.SeedAsync(store.Services, content, output, error), error.ToString());
        StringAssert.Contains(output.ToString(), "Processed 2 lesson files; Inserted 0; Updated 0; Unchanged 2");
        Assert.IsEmpty(writes.Commands);
    }

    [TestMethod]
    public async Task UpgradePreservesLegacyActiveAndDeletedCardsAndTheirReviews()
    {
        await using var store = SqlTestStore.Create(new ContentWriteProbe());
        await using var scope = store.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SpeakflowDbContext>();
        await db.GetService<IMigrator>().MigrateAsync(OldMigration);
        var userId = Guid.NewGuid();
        var cardId = Guid.NewGuid();
        var deletedId = Guid.NewGuid();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO AspNetUsers (Id, EmailConfirmed, PhoneNumberConfirmed, TwoFactorEnabled, LockoutEnabled, AccessFailedCount)
            VALUES ({userId}, 0, 0, 0, 0, 0);
            INSERT INTO Cards (Id, UserId, Front, Back, SeedKey, IsDeleted)
            VALUES ({cardId}, {userId}, N'thẻ cũ', N'old card', N'week-1', 0),
                   ({deletedId}, {userId}, N'thẻ đã xóa', N'deleted card', NULL, 1);
            INSERT INTO Reviews (CardId, UserId, Grade, ReviewedOn)
            VALUES ({cardId}, {userId}, 3, '2026-11-01'), ({deletedId}, {userId}, 1, '2026-11-02');
            """);

        using var paths = ContentSeederTests.CreateFixture();
        using var output = new StringWriter();
        using var error = new StringWriter();
        Assert.AreEqual(1, await ContentCommand.SeedAsync(store.Services, ContentSeederTests.Validate(paths), output, error));
        Assert.AreEqual("", output.ToString());
        StringAssert.Contains(error.ToString(), "bản di trú");
        StringAssert.Contains((await db.Database.GetPendingMigrationsAsync()).Single(), "LessonContent");

        var reviewsBefore = await db.Reviews.AsNoTracking().OrderBy(review => review.Id)
            .Select(review => new { review.Id, review.UserId, review.CardId, review.Grade, review.ReviewedOn, review.ReviewedAt })
            .ToArrayAsync();
        await db.Database.MigrateAsync();
        Assert.AreEqual(new SeedSummary(2, 2, 0, 0), await store.Seeder.SeedAsync(ContentSeederTests.Validate(paths)));
        var cards = await db.Cards.IgnoreQueryFilters().AsNoTracking().ToDictionaryAsync(card => card.Id);
        Assert.HasCount(2, cards);
        Assert.AreEqual(userId, cards[cardId].UserId);
        Assert.AreEqual("thẻ cũ", cards[cardId].Front);
        Assert.AreEqual("old card", cards[cardId].Back);
        Assert.AreEqual("week-1", cards[cardId].SeedKey);
        Assert.IsFalse(cards[cardId].IsDeleted);
        Assert.AreEqual("thẻ đã xóa", cards[deletedId].Front);
        Assert.AreEqual("deleted card", cards[deletedId].Back);
        Assert.IsTrue(cards[deletedId].IsDeleted);
        foreach (var card in cards.Values)
        {
            Assert.IsNull(card.FrontEn);
            Assert.IsNull(card.FrontVi);
            Assert.IsNull(card.SourceType);
            Assert.IsNull(card.SourceKey);
            Assert.IsNull(card.LessonId);
        }

        CollectionAssert.AreEqual(reviewsBefore, await db.Reviews.AsNoTracking().OrderBy(review => review.Id)
            .Select(review => new { review.Id, review.UserId, review.CardId, review.Grade, review.ReviewedOn, review.ReviewedAt })
            .ToArrayAsync());
        Assert.AreEqual(1, await db.Cards.CountAsync());
        await Assert.ThrowsExactlyAsync<SqlException>(() => db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO Cards (UserId, Front, Back, SeedKey) VALUES ({userId}, 'front', 'back', 'week-1');
            """));
    }

    [TestMethod]
    public async Task SqlServerEnforcesContentConstraintsAndUserScopedProvenanceAndFacts()
    {
        await using var store = SqlTestStore.Create(new ContentWriteProbe());
        await using var scope = store.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SpeakflowDbContext>();
        await db.Database.MigrateAsync();
        using var paths = ContentSeederTests.CreateFixture();
        await store.Seeder.SeedAsync(ContentSeederTests.Validate(paths));

        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var lessonId = await db.Lessons.Where(lesson => lesson.Number == 1).Select(lesson => lesson.Id).SingleAsync();
        db.Users.AddRange(new ApplicationUser { Id = a }, new ApplicationUser { Id = b });
        db.Cards.AddRange(new Card { UserId = a }, new Card { UserId = a },
            new Card { UserId = a, SourceKey = "Key", SourceType = "lesson", LessonId = lessonId },
            new Card { UserId = a, SourceKey = "key", SourceType = "note" },
            new Card { UserId = b, SourceKey = "Key", SourceType = "manual" });
        db.UserFacts.AddRange(new UserFact { UserId = a, Key = "company" },
            new UserFact { UserId = a, Key = "Company" }, new UserFact { UserId = b, Key = "company" });
        await db.SaveChangesAsync();
        Assert.AreEqual(5, await db.Cards.CountAsync());
        Assert.AreEqual(3, await db.UserFacts.CountAsync());

        var invalidSql = new[]
        {
            "INSERT INTO Stages ([Number], Title, Goal) VALUES (0, 'title', 'goal');",
            "INSERT INTO Stages ([Number], Title, Goal) VALUES (13, 'title', 'goal');",
            "UPDATE Lessons SET [Number] = 0 WHERE [Number] = 1;",
            "UPDATE Lessons SET [Number] = 85 WHERE [Number] = 1;",
            "UPDATE Lessons SET [Number] = 2 WHERE [Number] = 1;",
            "UPDATE Lessons SET StageNumber = 12 WHERE [Number] = 1;",
            "UPDATE Lessons SET Kind = 'Normal' WHERE [Number] = 1;",
            "UPDATE Lessons SET TalkType = 'other' WHERE [Number] = 1;",
            "UPDATE Lessons SET TalkType = 'fluency ' WHERE [Number] = 1;",
            "UPDATE Lessons SET ContentJson = N'bad JSON' WHERE [Number] = 1;",
            "UPDATE Lessons SET ContentVersion = 0 WHERE [Number] = 1;",
            "DELETE FROM Stages WHERE [Number] = 1;",
            "DELETE FROM Lessons WHERE [Number] = 1;",
            "UPDATE Cards SET SourceType = 'NOTE' WHERE SourceKey = N'key';",
            "UPDATE Cards SET SourceType = 'note ' WHERE SourceKey = N'key';",
            "UPDATE Cards SET LessonId = NEWID() WHERE SourceKey = N'key';",
            "UPDATE UserFacts SET [Key] = N'' WHERE [Key] = N'Company';",
            "UPDATE UserFacts SET UserId = NEWID() WHERE [Key] = N'Company';",
        };
        foreach (var sql in invalidSql)
            await Assert.ThrowsExactlyAsync<SqlException>(() => db.Database.ExecuteSqlRawAsync(sql));

        await Assert.ThrowsExactlyAsync<SqlException>(() => db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO Cards (UserId, Front, Back, SourceKey) VALUES ({a}, 'front', 'back', N'Key');
            """));
        await Assert.ThrowsExactlyAsync<SqlException>(() => db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO UserFacts (UserId, [Key], [Value]) VALUES ({a}, N'company', N'duplicate');
            """));

        Assert.AreEqual(1, await db.Database.SqlQuery<int>($"""
            SELECT CAST(COUNT(*) AS int) AS [Value] FROM sys.columns WHERE object_id = OBJECT_ID('Cards')
                AND name = 'SourceKey' AND max_length = 900 AND collation_name = 'Latin1_General_100_BIN2'
            """).SingleAsync());
        Assert.AreEqual(1, await db.Database.SqlQuery<int>($"""
            SELECT CAST(COUNT(*) AS int) AS [Value] FROM sys.columns WHERE object_id = OBJECT_ID('UserFacts')
                AND name = 'Key' AND max_length = 64 AND collation_name = 'Latin1_General_100_BIN2'
            """).SingleAsync());
    }

    [TestMethod]
    public async Task ActualMidBatchConstraintFailureRollsBackEarlierSqlWrites()
    {
        var writes = new ContentWriteProbe();
        await using var store = SqlTestStore.Create(writes);
        await using var scope = store.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SpeakflowDbContext>();
        await db.Database.MigrateAsync();
        await db.Database.ExecuteSqlRawAsync("ALTER TABLE Lessons ADD CONSTRAINT CK_Test_Fault CHECK ([Number] <> 2);");
        writes.Commands.Clear();
        using var paths = ContentSeederTests.CreateFixture();

        var error = await Assert.ThrowsExactlyAsync<DbUpdateException>(() => store.Seeder.SeedAsync(ContentSeederTests.Validate(paths)));
        Assert.IsInstanceOfType<SqlException>(error.InnerException);
        Assert.IsTrue(writes.Commands.First().Contains("[Stages]", StringComparison.Ordinal));
        Assert.IsTrue(writes.Commands.Skip(1).Any(command => command.Contains("[Lessons]", StringComparison.Ordinal)));
        Assert.AreEqual(0, await db.Stages.CountAsync());
        Assert.AreEqual(0, await db.Lessons.CountAsync());
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task SqlTransactionWithSimulatedCommitFaultKeepsCountsAndVersions(bool afterCommit)
    {
        var writes = new ContentWriteProbe();
        var fault = new SeedCommitFault();
        await using var store = SqlTestStore.Create(writes, fault);
        await using var scope = store.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SpeakflowDbContext>();
        await db.Database.MigrateAsync();
        using var paths = ContentSeederTests.CreateFixture();
        await store.Seeder.SeedAsync(ContentSeederTests.Validate(paths));
        var changed = LessonContentFixtures.Lesson();
        changed["goal"] = "Changed lesson";
        paths.WriteLesson(1, changed);

        writes.Commands.Clear();
        fault.Arm(afterCommit);
        Assert.AreEqual(new SeedSummary(2, 0, 1, 1), await store.Seeder.SeedAsync(ContentSeederTests.Validate(paths)));
        Assert.HasCount(afterCommit ? 1 : 2, writes.Commands);
        CollectionAssert.AreEqual(new[] { 2, 1 }, await db.Lessons.AsNoTracking().OrderBy(lesson => lesson.Number)
            .Select(lesson => lesson.ContentVersion).ToArrayAsync());
        Assert.IsNotNull(fault.RecoveryContext);
        Assert.AreNotEqual(fault.OriginalContext, fault.RecoveryContext);
    }

    [TestMethod]
    public async Task ReferenceDraftSeedsThroughExecutableAndInvalidEditLeavesStoredVersion()
    {
        await using var store = SqlTestStore.Create(new ContentWriteProbe());
        await using var scope = store.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SpeakflowDbContext>();
        await db.Database.MigrateAsync();
        var connectionString = db.Database.GetConnectionString()!;
        var reference = ReferenceLessonTests.FixtureDirectory;
        using var paths = new LessonContentFixtures();
        File.Copy(Path.Combine(reference, "stages.json"), Path.Combine(paths.DirectoryPath, "stages.json"));
        File.Copy(Path.Combine(reference, "L001.json"), Path.Combine(paths.DirectoryPath, "L001.json"));
        string[] args = ["seed-content", "--content-root", paths.DirectoryPath];

        async Task ExpectSeedSummaryAsync(string summary)
        {
            var result = await ContentCommandTests.RunApiAsync(paths.DirectoryPath, args, connectionString);
            Assert.AreEqual(0, result.ExitCode, result.Error);
            StringAssert.Contains(result.Output, $"Processed 1 lesson files; {summary}");
            Assert.AreEqual("", result.Error);
        }

        await ExpectSeedSummaryAsync("Inserted 1; Updated 0; Unchanged 0");
        var initial = await db.Lessons.AsNoTracking().SingleAsync();
        Assert.AreEqual(1, initial.ContentVersion);

        await ExpectSeedSummaryAsync("Inserted 0; Updated 0; Unchanged 1");
        var repeated = await db.Lessons.AsNoTracking().SingleAsync();
        Assert.AreEqual(initial.Id, repeated.Id);
        Assert.AreEqual(initial.ContentHash, repeated.ContentHash);
        Assert.AreEqual(1, repeated.ContentVersion);

        var json = JsonNode.Parse(await File.ReadAllTextAsync(Path.Combine(reference, "L001.json")))!.AsObject();
        json["shadowing"]![0]!["text"] = "A deliberate test edit.";
        paths.WriteLesson(1, json);
        await ExpectSeedSummaryAsync("Inserted 0; Updated 1; Unchanged 0");
        var edited = await db.Lessons.AsNoTracking().SingleAsync();
        Assert.AreEqual(initial.Id, edited.Id);
        Assert.AreEqual(2, edited.ContentVersion);
        Assert.AreNotEqual(initial.ContentHash, edited.ContentHash);

        json["talk"]!["context"] = "{{unknown}}";
        paths.WriteLesson(1, json);
        var rejected = await ContentCommandTests.RunApiAsync(paths.DirectoryPath, args, connectionString);
        Assert.AreEqual(1, rejected.ExitCode);
        StringAssert.Contains(rejected.Error, "L001.json: $.talk.context:");
        Assert.AreEqual("", rejected.Output);
        var afterRejection = await db.Lessons.AsNoTracking().SingleAsync();
        Assert.AreEqual(edited.Id, afterRejection.Id);
        Assert.AreEqual(edited.ContentVersion, afterRejection.ContentVersion);
        Assert.AreEqual(edited.ContentHash, afterRejection.ContentHash);
        Assert.AreEqual(edited.ContentJson, afterRejection.ContentJson);
    }

    private sealed class SqlTestStore(ServiceProvider services, string database) : IAsyncDisposable
    {
        private const string Prefix = "Speakflow_Issue7_Test_";

        public ServiceProvider Services => services;
        public ContentSeeder Seeder => new(services.GetRequiredService<IServiceScopeFactory>());

        public static SqlTestStore Create(ContentWriteProbe writes, SeedCommitFault? fault = null)
        {
            var configured = Environment.GetEnvironmentVariable("SPEAKFLOW_TEST_SQL_CONNECTION");
            if (string.IsNullOrWhiteSpace(configured))
                throw new InvalidOperationException("SqlServer tests require SPEAKFLOW_TEST_SQL_CONNECTION for a dedicated disposable instance.");

            var connection = new SqlConnectionStringBuilder(configured);
            var address = connection.DataSource.Split(',');
            var name = connection.InitialCatalog;
            if (address.Length != 2 || address[0] is not ("127.0.0.1" or "tcp:127.0.0.1")
                || !ushort.TryParse(address[1], out var port) || port == 0
                || !name.StartsWith(Prefix, StringComparison.Ordinal) || name.Length == Prefix.Length
                || name.Any(character => !(char.IsAsciiLetterOrDigit(character) || character == '_'))
                || connection.AttachDBFilename.Length != 0)
                throw new InvalidOperationException($"SqlServer tests require a loopback address with explicit port and a {Prefix} database.");

            // Each test migrates and drops only the fresh database it names here.
            var database = Prefix + Guid.NewGuid().ToString("N");
            connection.InitialCatalog = database;
            connection.Pooling = false;
            var services = new ServiceCollection().AddDbContext<SpeakflowDbContext>(options =>
            {
                options.UseSqlServer(connection.ConnectionString, sql =>
                {
                    sql.MaxBatchSize(1);
                    if (fault is null)
                        sql.EnableRetryOnFailure();
                    else
                        sql.ExecutionStrategy(dependencies => new SqlSeedFaultStrategy(dependencies));
                });
                options.AddInterceptors(writes);
                if (fault is not null)
                    options.AddInterceptors(fault);
            }).BuildServiceProvider();
            return new SqlTestStore(services, database);
        }

        public async ValueTask DisposeAsync()
        {
            try
            {
                await using var scope = services.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<SpeakflowDbContext>();
                if (db.Database.GetDbConnection().Database != database)
                    throw new InvalidOperationException("Unexpected disposable database name during cleanup.");
                await db.Database.EnsureDeletedAsync();
            }
            finally
            {
                await services.DisposeAsync();
            }
        }

        private sealed class SqlSeedFaultStrategy(ExecutionStrategyDependencies dependencies)
            : SqlServerRetryingExecutionStrategy(dependencies, maxRetryCount: 1, maxRetryDelay: TimeSpan.Zero,
                errorNumbersToAdd: null)
        {
            protected override bool ShouldRetryOn(Exception exception) =>
                exception is SeedTransientFault || base.ShouldRetryOn(exception);
        }
    }
}
