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
        var json = await db.Lessons.AsNoTracking().Where(lesson => lesson.Number == number)
            .Select(lesson => lesson.ContentJson).SingleOrDefaultAsync(ct);
        if (json is null)
            return ApiData.Missing();

        var userId = ApiData.UserId(context);
        var allowedKeys = LessonTokens.Keys.ToArray();
        var facts = await db.UserFacts.AsNoTracking()
            .Where(fact => fact.UserId == userId && allowedKeys.Contains(fact.Key))
            .ToDictionaryAsync(fact => fact.Key, fact => fact.Value, StringComparer.Ordinal, ct);
        var lesson = LessonPersonalizer.Personalize(JsonNode.Parse(json)!, facts);
        return Results.Json(lesson);
    }
}
