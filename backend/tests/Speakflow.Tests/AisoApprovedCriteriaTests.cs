using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Speakflow.Data;
using Speakflow.Data.Entities;

namespace Speakflow.Tests;

[TestClass]
public sealed class AisoApprovedCriteriaTests
{
    private const string Lessons = "/api/v1/lessons";

    [TestMethod]
    public async Task criterion_01_85d2a2487c99()
    {
        using var factory = new ApiFactory();
        await SeedAsync(factory, 3, 1);
        using var learner = factory.NewClient();
        await AuthTests.Login(learner);

        foreach (var part in new[] { 1, 1, 2, 3, 4 })
            AssertProgress(await PutAsync(learner, $"1/parts/{part}"), [], 2, 1);

        AssertProgress(await PutAsync(learner, "1/parts/5"), [1], 2, 3);
        await ExpectStatusAsync(learner, HttpMethod.Get, "3/practice", HttpStatusCode.OK);
        AssertProgress(await PutAsync(learner, "1/parts/5"), [1], 2, 3);
        AssertProgress(await PutAsync(learner, "3/completion"), [1, 3], 2, null);
    }

    [TestMethod]
    public async Task criterion_02_9fcd6df3e382()
    {
        using var factory = new ApiFactory();
        await SeedAsync(factory, 1, 2);
        using var learner = factory.NewClient();
        await AuthTests.Login(learner);

        await PutAsync(learner, "1/parts/1");
        AssertProgress(await PutAsync(learner, "1/parts/2"), [], 2, 1);

        AssertProgress(await PutAsync(learner, "1/completion"), [1], 2, 2);
        await ExpectStatusAsync(learner, HttpMethod.Get, "2/practice", HttpStatusCode.OK);
        AssertProgress(await PutAsync(learner, "1/completion"), [1], 2, 2);
        var practice = await learner.GetFromJsonAsync<JsonElement>($"{Lessons}/1/practice");
        CollectionAssert.AreEqual(new[] { 1, 2 }, Numbers(practice.GetProperty("completed_parts")));
    }

    [TestMethod]
    public async Task criterion_03_47aa8503fff5()
    {
        using var factory = new ApiFactory();
        await SeedAsync(factory, 10, 5, 2);
        using var learner = factory.NewClient();
        await AuthTests.Login(learner);

        var catalog = await learner.GetFromJsonAsync<JsonElement>(Lessons);
        CollectionAssert.AreEqual(new[] { 2, 5, 10 }, catalog.EnumerateArray()
            .Select(lesson => lesson.GetProperty("number").GetInt32()).ToArray());
        await ExpectStatusAsync(learner, HttpMethod.Get, "2/practice", HttpStatusCode.OK);
        foreach (var number in new[] { 5, 10 })
        {
            await ExpectStatusAsync(learner, HttpMethod.Get, $"{number}/practice", HttpStatusCode.Conflict);
            await ExpectStatusAsync(learner, HttpMethod.Put, $"{number}/parts/1", HttpStatusCode.Conflict);
            await ExpectStatusAsync(learner, HttpMethod.Put, $"{number}/completion", HttpStatusCode.Conflict);
        }

        AssertProgress(await PutAsync(learner, "2/completion"), [2], 3, 5);
        await ExpectStatusAsync(learner, HttpMethod.Get, "5/practice", HttpStatusCode.OK);
        await ExpectStatusAsync(learner, HttpMethod.Put, "10/completion", HttpStatusCode.Conflict);
        await ExpectStatusAsync(learner, HttpMethod.Put, "5/parts/6", HttpStatusCode.BadRequest);
    }

    [TestMethod]
    public async Task criterion_04_2c0add2f7dda()
    {
        using var factory = new ApiFactory();
        await SeedAsync(factory, [.. Enumerable.Range(1, 12).Reverse()]);
        using var learner = factory.NewClient();
        await AuthTests.Login(learner);

        foreach (var number in new[] { 1, 2, 3 })
            await PutAsync(learner, $"{number}/completion");

        AssertProgress(await learner.GetFromJsonAsync<JsonElement>($"{Lessons}/progress"), [1, 2, 3], 12, 4);
    }

    [TestMethod]
    public async Task criterion_05_f2ba395eafce()
    {
        using var factory = new ApiFactory();
        await SeedAsync(factory, 1, 4);
        using var learner = factory.NewClient();
        var cookie = await AuthTests.Login(learner);
        await PutAsync(learner, "1/parts/1");
        await PutAsync(learner, "1/parts/2");
        await PutAsync(learner, "1/completion");

        using var reloaded = factory.NewClient();
        reloaded.DefaultRequestHeaders.Add("Cookie", cookie);
        AssertProgress(await reloaded.GetFromJsonAsync<JsonElement>($"{Lessons}/progress"), [1], 2, 4);
        var practice = await reloaded.GetFromJsonAsync<JsonElement>($"{Lessons}/1/practice");
        Assert.IsTrue(practice.GetProperty("completed").GetBoolean());
        CollectionAssert.AreEqual(new[] { 1, 2 }, Numbers(practice.GetProperty("completed_parts")));
        foreach (var part in new[] { 3, 4, 5, 1, 2, 3, 4, 5 })
            AssertProgress(await PutAsync(reloaded, $"1/parts/{part}"), [1], 2, 4);

        using var anotherLearner = factory.NewClient();
        await AuthTests.Login(anotherLearner, "b@example.test");
        AssertProgress(await anotherLearner.GetFromJsonAsync<JsonElement>($"{Lessons}/progress"), [], 2, 1);
        await ExpectStatusAsync(anotherLearner, HttpMethod.Get, "4/practice", HttpStatusCode.Conflict);
        AssertProgress(await learner.GetFromJsonAsync<JsonElement>($"{Lessons}/progress"), [1], 2, 4);
    }

    private static async Task SeedAsync(ApiFactory factory, params int[] numbers)
    {
        await factory.InitializeAsync();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SpeakflowDbContext>();
        db.Stages.Add(new Stage { Number = 1, Title = "Test stage", Goal = "Practice" });
        foreach (var number in numbers)
        {
            db.Lessons.Add(new Lesson
            {
                Id = Guid.NewGuid(),
                Number = number,
                StageNumber = 1,
                Title = $"Lesson {number}",
                Kind = "normal",
                TalkType = "fluency",
                ContentJson = LessonContentFixtures.Lesson(number).ToJsonString(),
                ContentHash = new string('0', 64),
                ContentVersion = 1
            });
        }
        await db.SaveChangesAsync();
    }

    private static async Task<JsonElement> PutAsync(HttpClient client, string path)
    {
        using var response = await client.PutAsync($"{Lessons}/{path}", null);
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, await response.Content.ReadAsStringAsync());
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task ExpectStatusAsync(HttpClient client, HttpMethod method, string path, HttpStatusCode status)
    {
        using var request = new HttpRequestMessage(method, $"{Lessons}/{path}");
        using var response = await client.SendAsync(request);
        Assert.AreEqual(status, response.StatusCode, await response.Content.ReadAsStringAsync());
        if (status == HttpStatusCode.Conflict)
            Assert.AreEqual("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    private static int[] Numbers(JsonElement array) => array.EnumerateArray().Select(value => value.GetInt32()).ToArray();

    private static void AssertProgress(JsonElement progress, int[] completed, int total, int? next)
    {
        CollectionAssert.AreEqual(completed, Numbers(progress.GetProperty("completed_numbers")));
        Assert.AreEqual(total, progress.GetProperty("total").GetInt32());
        var nextNumber = progress.GetProperty("next_number");
        Assert.AreEqual(next, nextNumber.ValueKind == JsonValueKind.Null ? (int?)null : nextNumber.GetInt32());
    }
}
