using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Speakflow.Api.Content;
using Speakflow.Data;
using Speakflow.Data.Entities;

namespace Speakflow.Tests;

[TestClass]
public sealed class ReferenceLessonTests
{
    internal static string FixtureDirectory => Path.Combine(AppContext.BaseDirectory, "Fixtures", "Issue32Reference");

    [TestMethod]
    public async Task DraftFromIssue32PassesOfflineCli()
    {
        var result = await ContentCommandTests.RunApiAsync(Path.GetTempPath(), ["validate-content", "--content-root", FixtureDirectory]);

        Assert.AreEqual(0, result.ExitCode, result.Error);
        StringAssert.Contains(result.Output, "Processed 1 lesson files");
        Assert.AreEqual("", result.Error);
    }

    [TestMethod]
    public async Task DraftSeedsWithStableVersionsAndPersonalizesItsTalkContextFromOwnFacts()
    {
        using var factory = new ApiFactory();
        await factory.InitializeAsync();
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SpeakflowDbContext>();
        var seeder = new ContentSeeder(factory.Services.GetRequiredService<IServiceScopeFactory>());
        var batch = LessonContentValidator.Validate(FixtureDirectory);

        Assert.IsTrue(batch.IsValid, string.Join(Environment.NewLine, batch.Diagnostics));
        Assert.AreEqual(new SeedSummary(1, 1, 0, 0), await seeder.SeedAsync(batch.Content!));
        var stored = await db.Lessons.AsNoTracking().SingleAsync();
        Assert.AreEqual(1, stored.ContentVersion);
        Assert.AreEqual(1, stored.Number);
        CollectionAssert.AreEqual(new[] { 1, 2 }, await db.Stages.OrderBy(stage => stage.Number)
            .Select(stage => stage.Number).ToArrayAsync());

        var draftJson = await File.ReadAllTextAsync(Path.Combine(FixtureDirectory, "L001.json"));
        var original = JsonNode.Parse(draftJson)!.AsObject();
        var reordered = new JsonObject(original.Reverse()
            .Select(field => KeyValuePair.Create(field.Key, field.Value?.DeepClone())));
        using var fixture = new LessonContentFixtures();
        File.Copy(Path.Combine(FixtureDirectory, "stages.json"), Path.Combine(fixture.DirectoryPath, "stages.json"));
        fixture.WriteLesson(1, reordered);
        Assert.AreEqual(new SeedSummary(1, 0, 0, 1), await seeder.SeedAsync(ContentSeederTests.Validate(fixture)));
        var repeated = await db.Lessons.AsNoTracking().SingleAsync();
        Assert.AreEqual(stored.Id, repeated.Id);
        Assert.AreEqual(stored.ContentHash, repeated.ContentHash);
        Assert.AreEqual(1, repeated.ContentVersion);

        const string ownCompany = """Acme "North" {{role}}""";
        db.UserFacts.Add(new UserFact { UserId = factory.UserA, Key = "company", Value = ownCompany });
        await db.SaveChangesAsync();

        using var owner = factory.NewClient();
        using var other = factory.NewClient();
        await AuthTests.Login(owner);
        await AuthTests.Login(other, "b@example.test");

        var expected = (JsonObject)original.DeepClone();
        var context = expected["talk"]!["context"]!.GetValue<string>();
        StringAssert.Contains(context, "{{company}}");
        expected["talk"]!["context"] = context.Replace("{{company}}", ownCompany, StringComparison.Ordinal);
        Assert.IsTrue(JsonNode.DeepEquals(expected, await ReadDraftAsync(owner)));
        Assert.IsTrue(JsonNode.DeepEquals(original, await ReadDraftAsync(other)));

        var afterReads = await db.Lessons.AsNoTracking().SingleAsync();
        Assert.AreEqual(stored.ContentJson, afterReads.ContentJson);
        Assert.AreEqual(stored.ContentHash, afterReads.ContentHash);

        reordered["shadowing"]![0]!["text"] = "A deliberate test edit.";
        fixture.WriteLesson(1, reordered);
        Assert.AreEqual(new SeedSummary(1, 0, 1, 0), await seeder.SeedAsync(ContentSeederTests.Validate(fixture)));
        var edited = await db.Lessons.AsNoTracking().SingleAsync();
        Assert.AreEqual(stored.Id, edited.Id);
        Assert.AreEqual(2, edited.ContentVersion);
        Assert.AreNotEqual(stored.ContentHash, edited.ContentHash);
    }

    private static async Task<JsonNode?> ReadDraftAsync(HttpClient client)
    {
        using var response = await client.GetAsync("/api/v1/lessons/1");
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonNode>();
    }
}
