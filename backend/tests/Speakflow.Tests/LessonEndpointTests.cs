using System.Data.Common;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Speakflow.Api.Content;
using Speakflow.Data;
using Speakflow.Data.Entities;

namespace Speakflow.Tests;

[TestClass]
public sealed class LessonEndpointTests
{
    [TestMethod]
    public async Task CatalogIsOrderedSharedAndUsesOnlyCatalogFields()
    {
        var reads = new QueryProbe();
        using var factory = new ApiFactory(reads);
        await factory.InitializeAsync();
        using var client = factory.NewClient();
        await AuthTests.Login(client, "b@example.test");

        using var empty = await client.GetAsync("/api/v1/lessons");
        Assert.AreEqual(HttpStatusCode.OK, empty.StatusCode);
        Assert.AreEqual(0, (await empty.Content.ReadFromJsonAsync<JsonElement>()).GetArrayLength());
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SpeakflowDbContext>();
        using var paths = new LessonContentFixtures();
        paths.WriteStages(LessonContentFixtures.Stage(), LessonContentFixtures.Stage(2));
        paths.WriteLesson(84, LessonContentFixtures.Lesson(84, 2));
        paths.WriteLesson(1);
        await SeedAsync(factory, paths);
        db.UserFacts.Add(new UserFact { UserId = factory.UserB, Key = "company", Value = "Private B" });
        await db.SaveChangesAsync();

        reads.Commands.Clear();
        using var response = await client.GetAsync("/api/v1/lessons");
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual("no-store", response.Headers.CacheControl!.ToString());
        var catalog = await response.Content.ReadFromJsonAsync<JsonElement>();
        CollectionAssert.AreEqual(new[] { 1, 84 }, catalog.EnumerateArray().Select(entry => entry.GetProperty("number").GetInt32()).ToArray());
        foreach (var entry in catalog.EnumerateArray())
        {
            CollectionAssert.AreEquivalent(new[] { "number", "stage", "title", "kind" },
                entry.EnumerateObject().Select(field => field.Name).ToArray());
            Assert.AreEqual("Fixture {{company}}", entry.GetProperty("title").GetString());
        }
        Assert.AreEqual(2, catalog[1].GetProperty("stage").GetInt32());
        Assert.IsTrue(reads.Commands.Any(sql => sql.Contains("FROM \"Lessons\"", StringComparison.Ordinal)));
        Assert.IsFalse(reads.Commands.Any(sql => sql.Contains("UserFacts", StringComparison.Ordinal)));
    }

    [TestMethod]
    public async Task DetailUsesOwnFactsWithoutChangingSourceKeysReviewArraysOrStoredJson()
    {
        var reads = new QueryProbe();
        using var factory = new ApiFactory(reads);
        await factory.InitializeAsync();
        using var a = factory.NewClient();
        using var b = factory.NewClient();
        await AuthTests.Login(a);
        await AuthTests.Login(b, "b@example.test");
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SpeakflowDbContext>();

        using var paths = new LessonContentFixtures();
        paths.WriteStages(LessonContentFixtures.Stage());
        var normal = LessonContentFixtures.Lesson();
        normal["goal"] = "{{role}}";
        normal["cards"]![0]!["frontEn"] = "Front {{company}}";
        paths.WriteLesson(1, normal);
        paths.WriteLesson(2, LessonContentFixtures.Review(2, 1));
        await SeedAsync(factory, paths);
        const string textA = "A \"quoted\" <markup> {{role}}";
        db.UserFacts.AddRange(new UserFact { UserId = factory.UserA, Key = "company", Value = textA },
            new UserFact { UserId = factory.UserA, Key = "Company", Value = "Wrong case" },
            new UserFact { UserId = factory.UserB, Key = "company", Value = "Private B" },
            new UserFact { UserId = factory.UserB, Key = "role", Value = "Private role B" });
        await db.SaveChangesAsync();
        var before = await db.Lessons.AsNoTracking().OrderBy(lesson => lesson.Number).Select(lesson => lesson.ContentJson).ToArrayAsync();

        foreach (var (client, company, role) in new[] { (a, textA, "{{role}}"), (b, "Private B", "Private role B") })
        {
            using var response = await client.GetAsync("/api/v1/lessons/1");
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
            var lesson = await response.Content.ReadFromJsonAsync<JsonNode>();
            var expected = (JsonObject)normal.DeepClone();
            expected["title"] = $"Fixture {company}";
            expected["goal"] = role;
            expected["cards"]![0]!["frontEn"] = $"Front {company}";
            Assert.IsTrue(JsonNode.DeepEquals(expected, lesson), lesson!.ToJsonString());
            Assert.IsNotNull(lesson["talkType"]);
            Assert.IsNotNull(lesson["cards"]![0]!["hintVi"]);

            using var review = await client.GetAsync("/api/v1/lessons/2");
            Assert.AreEqual(HttpStatusCode.OK, review.StatusCode);
            var content = await review.Content.ReadFromJsonAsync<JsonElement>();
            Assert.AreEqual("[1]", content.GetProperty("talk").GetRawText());
        }

        CollectionAssert.AreEqual(before, await db.Lessons.AsNoTracking().OrderBy(lesson => lesson.Number)
            .Select(lesson => lesson.ContentJson).ToArrayAsync());
        var factsQuery = reads.Commands.First(sql => sql.Contains("FROM \"UserFacts\"", StringComparison.Ordinal));
        StringAssert.Contains(factsQuery, "WHERE");
        StringAssert.Contains(factsQuery, "\"UserId\" =");
        StringAssert.Contains(factsQuery, "\"Key\" IN");
    }

    [TestMethod]
    public async Task RequiresAuthenticationAndHttpsAndTreatsAbsentNumbersAsMissing()
    {
        using var factory = new ApiFactory();
        await factory.InitializeAsync();
        using var client = factory.NewClient();

        foreach (var path in new[] { "/api/v1/lessons", "/api/v1/lessons/99" })
        {
            using var anonymous = await client.GetAsync(path);
            await AssertProblemAsync(anonymous, HttpStatusCode.Unauthorized);
            Assert.IsNull(anonymous.Headers.Location);
        }

        var cookie = await AuthTests.Login(client);
        using var missing = await client.GetAsync("/api/v1/lessons/99");
        await AssertProblemAsync(missing, HttpStatusCode.NotFound, "Không tìm thấy dữ liệu.");
        using var nonInteger = await client.GetAsync("/api/v1/lessons/invalid");
        await AssertProblemAsync(nonInteger, HttpStatusCode.NotFound);
        using var plaintext = await client.GetAsync("http://localhost/api/v1/lessons");
        await AssertProblemAsync(plaintext, HttpStatusCode.BadRequest, "Kết nối phải sử dụng HTTPS.");
        using var logout = await client.PostAsync("/api/auth/logout", null);
        Assert.AreEqual(HttpStatusCode.NoContent, logout.StatusCode);
        client.DefaultRequestHeaders.Remove("Cookie");
        client.DefaultRequestHeaders.Add("Cookie", cookie);
        using var revoked = await client.GetAsync("/api/v1/lessons/99");
        await AssertProblemAsync(revoked, HttpStatusCode.Unauthorized);
    }

    private static async Task SeedAsync(ApiFactory factory, LessonContentFixtures paths)
    {
        var seeder = new ContentSeeder(factory.Services.GetRequiredService<IServiceScopeFactory>());
        await seeder.SeedAsync(ContentSeederTests.Validate(paths));
    }

    private static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status, string? detail = null)
    {
        Assert.AreEqual(status, response.StatusCode, await response.Content.ReadAsStringAsync());
        Assert.AreEqual("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        var actualDetail = problem.GetProperty("detail").GetString();
        Assert.IsFalse(string.IsNullOrWhiteSpace(actualDetail));
        if (detail is not null)
            Assert.AreEqual(detail, actualDetail);
    }

    private sealed class QueryProbe : DbCommandInterceptor
    {
        public List<string> Commands { get; } = [];

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command,
            CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            Commands.Add(command.CommandText);
            return ValueTask.FromResult(result);
        }
    }
}
