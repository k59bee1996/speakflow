using System.Data;
using Microsoft.EntityFrameworkCore;
using Speakflow.Data;
using Speakflow.Data.Entities;

namespace Speakflow.Api.Content;

public sealed record SeedSummary(int Processed, int Inserted, int Updated, int Unchanged);

public sealed class ContentCommitUncertainException()
    : Exception("Chưa thể xác nhận kết quả nạp nội dung trong cơ sở dữ liệu.");

public sealed class ContentSeeder(IServiceScopeFactory scopeFactory)
{
    public async Task<SeedSummary> SeedAsync(ValidatedContentSet content, CancellationToken ct = default)
    {
        await using var strategyScope = scopeFactory.CreateAsyncScope();
        var strategyDb = strategyScope.ServiceProvider.GetRequiredService<SpeakflowDbContext>();
        var strategy = strategyDb.Database.CreateExecutionStrategy();
        var stageNumbers = content.Stages.Select(stage => stage.Number).ToArray();
        var lessonNumbers = content.Lessons.Select(lesson => lesson.Number).ToArray();
        SeedPlan? pendingCommit = null;

        try
        {
            return await strategy.ExecuteAsync(async token =>
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<SpeakflowDbContext>();
                await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
                var rows = await ReadRowsAsync(db, stageNumbers, lessonNumbers, token);
                var current = Snapshot.From(rows);

                if (pendingCommit is not null)
                {
                    if (current.Matches(pendingCommit.Desired))
                        return pendingCommit.Summary;
                    if (!current.Matches(pendingCommit.Baseline))
                        throw new ContentCommitUncertainException();
                }

                var plan = pendingCommit ?? CreatePlan(content, current);
                Apply(db, rows, plan.Desired);
                if (db.ChangeTracker.HasChanges())
                    await db.SaveChangesAsync(token);

                // A dropped acknowledgement can follow a successful commit. Keep the original
                // versions, IDs and counts until a fresh transaction can distinguish both outcomes.
                pendingCommit = plan;
                await transaction.CommitAsync(token);
                return plan.Summary;
            }, ct);
        }
        catch (Exception) when (pendingCommit is not null)
        {
            Snapshot current;
            try
            {
                current = await strategy.ExecuteAsync(async token =>
                {
                    await using var scope = scopeFactory.CreateAsyncScope();
                    var db = scope.ServiceProvider.GetRequiredService<SpeakflowDbContext>();
                    await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
                    var rows = await ReadRowsAsync(db, stageNumbers, lessonNumbers, token);
                    return Snapshot.From(rows);
                }, ct);
            }
            catch (Exception)
            {
                throw new ContentCommitUncertainException();
            }

            if (current.Matches(pendingCommit.Desired))
                return pendingCommit.Summary;
            if (current.Matches(pendingCommit.Baseline))
                throw;
            throw new ContentCommitUncertainException();
        }
    }

    private static async Task<SeedRows> ReadRowsAsync(SpeakflowDbContext db, int[] stageNumbers, int[] lessonNumbers,
        CancellationToken ct)
    {
        var stages = await db.Stages.Where(stage => stageNumbers.Contains(stage.Number))
            .ToDictionaryAsync(stage => stage.Number, ct);
        var lessons = await db.Lessons.Where(lesson => lessonNumbers.Contains(lesson.Number))
            .ToDictionaryAsync(lesson => lesson.Number, ct);
        return new(stages, lessons);
    }

    private static SeedPlan CreatePlan(ValidatedContentSet content, Snapshot baseline)
    {
        var stages = content.Stages.ToDictionary(stage => stage.Number,
            stage => new StageValues(stage.Title, stage.Goal));
        var lessons = new Dictionary<int, LessonValues>();
        var inserted = 0;
        var updated = 0;

        foreach (var lesson in content.Lessons)
        {
            if (!baseline.Lessons.TryGetValue(lesson.Number, out var current))
            {
                lessons.Add(lesson.Number, LessonValues.Create(lesson, Guid.NewGuid(), 1));
                inserted++;
            }
            else if (current.Hash != lesson.Content.Hash)
            {
                lessons.Add(lesson.Number, LessonValues.Create(lesson, current.Id, checked(current.Version + 1)));
                updated++;
            }
            else
            {
                lessons.Add(lesson.Number, current);
            }
        }

        var processed = content.Lessons.Length;
        return new(baseline, new Snapshot(stages, lessons),
            new SeedSummary(processed, inserted, updated, processed - inserted - updated));
    }

    private static void Apply(SpeakflowDbContext db, SeedRows rows, Snapshot desired)
    {
        foreach (var (number, values) in desired.Stages)
        {
            if (!rows.Stages.TryGetValue(number, out var stage))
            {
                stage = new Stage { Number = number };
                db.Stages.Add(stage);
            }
            stage.Title = values.Title;
            stage.Goal = values.Goal;
        }

        foreach (var (number, values) in desired.Lessons)
        {
            if (!rows.Lessons.TryGetValue(number, out var lesson))
            {
                lesson = new Lesson { Id = values.Id, Number = number };
                db.Lessons.Add(lesson);
            }
            lesson.StageNumber = values.StageNumber;
            lesson.Title = values.Title;
            lesson.Kind = values.Kind;
            lesson.TalkType = values.TalkType;
            lesson.ContentJson = values.Json;
            lesson.ContentHash = values.Hash;
            lesson.ContentVersion = values.Version;
        }
    }

    private sealed record SeedRows(Dictionary<int, Stage> Stages, Dictionary<int, Lesson> Lessons);
    private sealed record SeedPlan(Snapshot Baseline, Snapshot Desired, SeedSummary Summary);
    private sealed record StageValues(string Title, string Goal);

    private sealed record LessonValues(Guid Id, int StageNumber, string Title, string Kind, string TalkType,
        string Json, string Hash, int Version)
    {
        public static LessonValues Create(ValidatedLesson lesson, Guid id, int version) =>
            new(id, lesson.Stage, lesson.Title, lesson.Kind, lesson.TalkType, lesson.Content.Json, lesson.Content.Hash, version);

        public static LessonValues From(Lesson lesson) =>
            new(lesson.Id, lesson.StageNumber, lesson.Title, lesson.Kind, lesson.TalkType, lesson.ContentJson,
                lesson.ContentHash, lesson.ContentVersion);
    }

    private sealed record Snapshot(Dictionary<int, StageValues> Stages, Dictionary<int, LessonValues> Lessons)
    {
        public static Snapshot From(SeedRows rows) => new(
            rows.Stages.ToDictionary(row => row.Key, row => new StageValues(row.Value.Title, row.Value.Goal)),
            rows.Lessons.ToDictionary(row => row.Key, row => LessonValues.From(row.Value)));

        public bool Matches(Snapshot other) => Stages.Count == other.Stages.Count && Lessons.Count == other.Lessons.Count
            && Stages.All(row => other.Stages.TryGetValue(row.Key, out var stage) && row.Value == stage)
            && Lessons.All(row => other.Lessons.TryGetValue(row.Key, out var lesson) && row.Value == lesson);
    }
}
