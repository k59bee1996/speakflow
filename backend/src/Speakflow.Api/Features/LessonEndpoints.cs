using System.Data;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Speakflow.Api.Content;
using Speakflow.Data;

namespace Speakflow.Api.Features;

public static class LessonEndpoints
{
    public static void MapLessonEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var lessons = endpoints.MapGroup("/api/v1/lessons").RequireAuthorization();
        lessons.MapGet("", ListAsync);
        lessons.MapGet("/{number:int}", DetailAsync);
        lessons.MapGet("/progress", ProgressAsync);
        lessons.MapGet("/{number:int}/practice", PracticeAsync);
        lessons.MapPut("/{number:int}/parts/{part:int}", RecordPartAsync);
        lessons.MapPut("/{number:int}/completion", (int number, HttpContext context, SpeakflowDbContext db, CancellationToken ct) =>
            RecordAsync(number, null, context, db, ct));
    }

    private static async Task<IResult> ListAsync(SpeakflowDbContext db, CancellationToken ct)
    {
        var lessons = await db.Lessons.AsNoTracking().OrderBy(lesson => lesson.Number)
            .Select(lesson => new { lesson.Number, Stage = lesson.StageNumber, lesson.Title, lesson.Kind })
            .ToArrayAsync(ct);
        return Results.Ok(lessons);
    }

    private static async Task<IResult> DetailAsync(int number, HttpContext context, SpeakflowDbContext db, CancellationToken ct)
    {
        var lesson = await ReadLessonAsync(number, ApiData.UserId(context), db, ct);
        return lesson is null ? ApiData.Missing() : Results.Json(lesson);
    }

    private static async Task<JsonNode?> ReadLessonAsync(int number, Guid userId, SpeakflowDbContext db, CancellationToken ct)
    {
        var json = await db.Lessons.AsNoTracking().Where(lesson => lesson.Number == number)
            .Select(lesson => lesson.ContentJson).SingleOrDefaultAsync(ct);
        if (json is null)
            return null;

        var allowedKeys = LessonTokens.Keys.ToArray();
        var facts = await db.UserFacts.AsNoTracking()
            .Where(fact => fact.UserId == userId && allowedKeys.Contains(fact.Key))
            .ToDictionaryAsync(fact => fact.Key, fact => fact.Value, StringComparer.Ordinal, ct);
        return LessonPersonalizer.Personalize(JsonNode.Parse(json)!, facts);
    }

    private static async Task<IResult> ProgressAsync(HttpContext context, SpeakflowDbContext db, CancellationToken ct)
    {
        var progress = await ReadProgressAsync(ApiData.UserId(context), db, ct);
        return progress is null ? ApiData.Missing() : Results.Ok(progress.Snapshot());
    }

    private static async Task<IResult> PracticeAsync(int number, HttpContext context, SpeakflowDbContext db, CancellationToken ct)
    {
        var userId = ApiData.UserId(context);
        var progress = await ReadProgressAsync(userId, db, ct);
        if (progress is null || !progress.Contains(number))
            return ApiData.Missing();
        if (!progress.CanPractice(number))
            return Locked();

        var lesson = await ReadLessonAsync(number, userId, db, ct);
        return lesson is null ? ApiData.Missing() : Results.Ok(new
        {
            Lesson = lesson,
            CompletedParts = progress.CompletedParts(number),
            Completed = progress.IsComplete(number),
        });
    }

    private static Task<IResult> RecordPartAsync(int number, int part, HttpContext context, SpeakflowDbContext db, CancellationToken ct) =>
        part is < 1 or > LessonProgress.PartCount
            ? Task.FromResult(ApiData.Invalid("Phần học không hợp lệ."))
            : RecordAsync(number, part, context, db, ct);

    private static Task<IResult> RecordAsync(int number, int? part, HttpContext context, SpeakflowDbContext db, CancellationToken ct)
    {
        var userId = ApiData.UserId(context);
        return db.Database.CreateExecutionStrategy().ExecuteAsync<IResult>(async () =>
        {
            db.ChangeTracker.Clear();
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            var profile = await db.Profiles.SingleOrDefaultAsync(profile => profile.UserId == userId, ct);
            if (profile is null)
                return ApiData.Missing();

            var progress = new LessonProgress(await CatalogNumbersAsync(db, ct), profile.Checks);
            if (!progress.Contains(number))
                return ApiData.Missing();
            if (!progress.CanPractice(number))
                return Locked();

            if ((part.HasValue || !progress.IsComplete(number)) && progress.Record(number, part))
            {
                profile.Checks = progress.SavedChecks();
                await db.SaveChangesAsync(ct);
            }
            await tx.CommitAsync(ct);
            return Results.Ok(progress.Snapshot());
        });
    }

    private static async Task<LessonProgress?> ReadProgressAsync(Guid userId, SpeakflowDbContext db, CancellationToken ct)
    {
        var checks = await db.Profiles.AsNoTracking().Where(profile => profile.UserId == userId)
            .Select(profile => profile.Checks).SingleOrDefaultAsync(ct);
        return checks is null ? null : new LessonProgress(await CatalogNumbersAsync(db, ct), checks);
    }

    private static Task<int[]> CatalogNumbersAsync(SpeakflowDbContext db, CancellationToken ct) =>
        db.Lessons.AsNoTracking().OrderBy(lesson => lesson.Number).Select(lesson => lesson.Number).ToArrayAsync(ct);

    private static IResult Locked() =>
        Results.Problem(statusCode: 409, detail: "Bạn cần hoàn thành các buổi trước để mở buổi này.");
}
