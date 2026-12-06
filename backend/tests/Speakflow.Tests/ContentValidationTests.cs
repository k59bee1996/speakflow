using System.Text.Json.Nodes;
using Speakflow.Api.Content;

namespace Speakflow.Tests;

[TestClass]
public sealed class ContentValidationTests
{
    public static IEnumerable<object[]> RequiredFields()
    {
        var lessonFields = new[]
        {
            "number", "stage", "title", "goal", "kind", "talkType", "shadowing", "shadowing/0/text",
            "shadowing/0/note", "cards", "cards/0/key", "cards/0/frontEn", "cards/0/back", "cards/0/hintVi",
            "talk", "talk/prompt", "talk/context", "talk/steps", "talk/steps/0/name", "talk/steps/0/sample",
            "talk/steps/0/keywords", "qa", "qa/prompt", "qa/questions", "journal",
        };
        foreach (var field in lessonFields)
        {
            yield return [false, field, true];
            yield return [false, field, false];
        }

        foreach (var field in new[] { "number", "title", "goal" })
        {
            yield return [true, field, true];
            yield return [true, field, false];
        }
    }

    [TestMethod]
    [DynamicData(nameof(RequiredFields))]
    public void RejectsMissingAndWrongTypeForEveryRequiredField(bool stage, string field, bool remove)
    {
        using var fixture = ValidFixture();
        var document = stage ? LessonContentFixtures.Stage() : LessonContentFixtures.Lesson();
        var parts = field.Split('/');
        JsonNode parent = document;
        foreach (var part in parts[..^1])
            parent = int.TryParse(part, out var index) ? parent[index]! : parent[part]!;
        if (remove)
            parent.AsObject().Remove(parts[^1]);
        else
            parent[parts[^1]] = true;

        if (stage)
            fixture.WriteStages(document);
        else
            fixture.WriteLesson(1, document);

        var path = string.Concat(parts.Select(part => int.TryParse(part, out _) ? $"[{part}]" : $".{part}"));
        AssertInvalid(fixture, stage ? "stages.json" : "L001.json", (stage ? "$[0]" : "$") + path);
    }

    [TestMethod]
    [DataRow("number", "0")]
    [DataRow("number", "85")]
    [DataRow("number", "1.000000000000000000000000000000001")]
    [DataRow("number", "1e-400")]
    [DataRow("number", "1e99999999999999999999999999")]
    [DataRow("number", "2")]
    [DataRow("stage", "0")]
    [DataRow("stage", "13")]
    [DataRow("stage", "2")]
    [DataRow("kind", "\"Normal\"")]
    [DataRow("talkType", "\"Fluency\"")]
    [DataRow("title", "\"  \"")]
    [DataRow("goal", "\"\"")]
    public void RejectsBadLessonScalars(string property, string json)
    {
        using var fixture = ValidFixture();
        var lesson = LessonContentFixtures.Lesson();
        lesson[property] = JsonNode.Parse(json);
        fixture.WriteLesson(1, lesson);
        AssertInvalid(fixture, "L001.json", "$." + property);
    }

    [TestMethod]
    [DataRow("shadowing", 4)]
    [DataRow("shadowing", 6)]
    [DataRow("cards", 4)]
    [DataRow("cards", 8)]
    [DataRow("talk.steps", 3)]
    [DataRow("talk.steps", 5)]
    [DataRow("talk.steps.0.keywords", 0)]
    [DataRow("qa.questions", 4)]
    [DataRow("qa.questions", 6)]
    [DataRow("journal", 1)]
    [DataRow("journal", 3)]
    public void RejectsBadCollectionSizes(string property, int size)
    {
        using var fixture = ValidFixture();
        var lesson = LessonContentFixtures.Lesson();
        JsonNode current = lesson;
        var path = "$";
        foreach (var name in property.Split('.'))
        {
            if (int.TryParse(name, out var index))
            {
                current = current[index]!;
                path += $"[{index}]";
            }
            else
            {
                current = current[name]!;
                path += "." + name;
            }
        }

        var array = current.AsArray();
        while (array.Count > size)
            array.RemoveAt(array.Count - 1);
        while (array.Count < size)
            array.Add(array[0]!.DeepClone());
        fixture.WriteLesson(1, lesson);
        AssertInvalid(fixture, "L001.json", path);
    }

    [TestMethod]
    [DataRow("shadowing", 1, "$.shadowing[1]")]
    [DataRow("cards", 2, "$.cards[2]")]
    [DataRow("journal", 1, "$.journal[1]")]
    public void RejectsWrongArrayElementTypes(string key, int index, string path)
    {
        using var fixture = ValidFixture();
        var lesson = LessonContentFixtures.Lesson();
        lesson[key]![index] = true;
        fixture.WriteLesson(1, lesson);
        AssertInvalid(fixture, "L001.json", path);
    }

    [TestMethod]
    [DataRow("{{unknown}}")]
    [DataRow("{{COMPANY}}")]
    [DataRow("{{ company}}")]
    [DataRow("{{company }}")]
    [DataRow("{{}}")]
    [DataRow("{{{{company}}}}")]
    [DataRow("{{company")]
    [DataRow("company}}")]
    [DataRow("{{company}} followed by }}")]
    public void RejectsMalformedOrUnknownTokensRecursively(string token)
    {
        using var fixture = ValidFixture();
        var lesson = LessonContentFixtures.Lesson();
        lesson["talk"]!["steps"]![2]!["keywords"]![0] = token;
        fixture.WriteLesson(1, lesson);
        AssertInvalid(fixture, "L001.json", "$.talk.steps[2].keywords[0]");
    }

    [TestMethod]
    public void AcceptsBoundariesBothReviewFormsAndUtf8Bom()
    {
        using var fixture = new LessonContentFixtures();
        var lastStage = LessonContentFixtures.Stage(12);
        lastStage["goal"] = "Stage metadata {{literal}}, not a lesson token.";
        fixture.WriteStages(LessonContentFixtures.Stage(), lastStage);
        fixture.WriteLesson(1);
        var reviewObject = LessonContentFixtures.Lesson(2);
        reviewObject["kind"] = "review";
        fixture.WriteLesson(2, reviewObject);

        var lesson = LessonContentFixtures.Review(84, 1, 2);
        lesson["stage"] = 12;
        lesson["cards"]!.AsArray().Add(LessonContentFixtures.Card("card-6"));
        lesson["cards"]!.AsArray().Add(LessonContentFixtures.Card("CARD-6"));
        lesson["goal"] = "{single} {{company}}{{role}} {{years}} {{area}} {{previous}} {{project}} {{result}} {{goal}}";
        fixture.WriteRaw("L084.json", "\uFEFF" + lesson.ToJsonString().Replace("\"number\":84", "\"number\":84.000e0")
            .Replace("[1,2]", "[100e-2,2.0]"));
        fixture.WriteRaw("README.md", "Ignored.");

        var result = LessonContentValidator.Validate(fixture.DirectoryPath);
        Assert.IsTrue(result.IsValid, string.Join(Environment.NewLine, result.Diagnostics));
        CollectionAssert.AreEqual(new[] { 1, 2, 84 }, result.Content!.Lessons.Select(lesson => lesson.Number).ToArray());
        CollectionAssert.AreEqual(new[] { 1, 12 }, result.Content.Stages.Select(stage => stage.Number).ToArray());
    }

    [TestMethod]
    [DataRow("[]", "$.talk")]
    [DataRow("[1,1]", "$.talk[1]")]
    [DataRow("[3]", "$.talk[0]")]
    [DataRow("[2]", "$.talk[0]")]
    [DataRow("[0]", "$.talk[0]")]
    [DataRow("[1.5]", "$.talk[0]")]
    [DataRow("[\"1\"]", "$.talk[0]")]
    public void RejectsInvalidReviewReferences(string references, string path)
    {
        using var fixture = ValidFixture();
        fixture.WriteLesson(3);
        var review = LessonContentFixtures.Review();
        review["talk"] = JsonNode.Parse(references);
        fixture.WriteLesson(2, review);
        AssertInvalid(fixture, "L002.json", path);
    }

    [TestMethod]
    public void RejectsReferencesToEarlierLessonsMissingFromTheSet()
    {
        using var fixture = ValidFixture();
        fixture.WriteLesson(3, LessonContentFixtures.Review(3, 2));
        AssertInvalid(fixture, "L003.json", "$.talk[0]");
    }

    [TestMethod]
    public void RejectsArraysForNormalTalk()
    {
        using var fixture = ValidFixture();
        var lesson = LessonContentFixtures.Lesson(2);
        lesson["talk"] = new JsonArray(1);
        fixture.WriteLesson(2, lesson);
        AssertInvalid(fixture, "L002.json", "$.talk");
    }

    [TestMethod]
    public void RejectsDuplicateStageLessonAndCardNumbersOrKeys()
    {
        using var fixture = ValidFixture();
        fixture.WriteStages(LessonContentFixtures.Stage(), LessonContentFixtures.Stage());
        var lesson = LessonContentFixtures.Lesson();
        lesson["cards"]![1]!["key"] = "card-1";
        fixture.WriteLesson(2, lesson);
        var result = LessonContentValidator.Validate(fixture.DirectoryPath);
        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Diagnostics.Any(d => d.File == "stages.json" && d.Path == "$[1].number"
            && d.Message.Contains("trùng", StringComparison.Ordinal)));
        Assert.IsTrue(result.Diagnostics.Any(d => d.File == "L002.json" && d.Path == "$.number"
            && d.Message.Contains("trùng", StringComparison.Ordinal)));
        Assert.IsTrue(result.Diagnostics.Any(d => d.File == "L002.json" && d.Path == "$.cards[1].key"));
    }

    [TestMethod]
    [DataRow("L001.json", """{"number":1,"number":1}""", "$.number")]
    [DataRow("L001.json", """{"talk":{"prompt":"Q","prompt":"R"}}""", "$.talk.prompt")]
    [DataRow("L001.json", """{"extra":1}""", "$.extra")]
    [DataRow("L001.json", """{"talk":{"extra":1}}""", "$.talk.extra")]
    [DataRow("stages.json", """[{"number":1,"number":1}]""", "$[0].number")]
    [DataRow("stages.json", """[{"number":1,"extra":1}]""", "$[0].extra")]
    [DataRow("stages.json", """{"number":1}""", "$")]
    [DataRow("stages.json", "[]", "$")]
    [DataRow("stages.json", """[{"number":0,"title":"Stage","goal":"Goal"}]""", "$[0].number")]
    [DataRow("stages.json", """[{"number":13,"title":"Stage","goal":"Goal"}]""", "$[0].number")]
    [DataRow("L001.json", """{"title":"\uD800"}""", "$.title")]
    [DataRow("L001.json", """{"number":1,}""", "$")]
    [DataRow("L001.json", """{/* comment */"number":1}""", "$")]
    [DataRow("L001.json", "{", "$")]
    [DataRow("L001.json", "[]", "$")]
    public void RejectsOpenSchemaAndMalformedJson(string file, string contents, string path)
    {
        using var fixture = ValidFixture();
        fixture.WriteRaw(file, contents);
        AssertInvalid(fixture, file, path);
    }

    [TestMethod]
    [DataRow("extra.json")]
    [DataRow("sub/L002.json")]
    [DataRow("sub/stages.json")]
    [DataRow("L000.json")]
    [DataRow("L085.json")]
    [DataRow("L01.json")]
    [DataRow("L002.JSON")]
    public void RejectsUnexpectedJsonFiles(string file)
    {
        using var fixture = ValidFixture();
        fixture.WriteRaw(file, "{}");
        AssertInvalid(fixture, file, "$");
    }

    [TestMethod]
    public void RejectsMissingEmptyAndUnreadableInputs()
    {
        using var fixture = new LessonContentFixtures();
        AssertInvalid(fixture, "$", "$");
        Assert.IsFalse(LessonContentValidator.Validate(Path.Combine(fixture.DirectoryPath, "missing")).IsValid);
        fixture.WriteLesson(1);
        AssertInvalid(fixture, "stages.json", "$");
        fixture.WriteStages(LessonContentFixtures.Stage());
        var path = Path.Combine(fixture.DirectoryPath, "L001.json");
        Assert.IsFalse(LessonContentValidator.Validate(path).IsValid);
        File.WriteAllBytes(path, [0x7B, 0xFF, 0x7D]);
        AssertInvalid(fixture, "L001.json", "$");

        // FileShare.None deterministically denies a second open on the contract's Windows host.
        if (OperatingSystem.IsWindows())
        {
            fixture.WriteLesson(1);
            using var locked = File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            AssertInvalid(fixture, "L001.json", "$");
        }
    }

    private static LessonContentFixtures ValidFixture()
    {
        var fixture = new LessonContentFixtures();
        fixture.WriteStages(LessonContentFixtures.Stage());
        fixture.WriteLesson(1);
        return fixture;
    }

    private static void AssertInvalid(LessonContentFixtures fixture, string file, string path)
    {
        var result = LessonContentValidator.Validate(fixture.DirectoryPath);
        Assert.IsFalse(result.IsValid);
        Assert.IsNull(result.Content);
        Assert.IsTrue(result.Diagnostics.Any(diagnostic => diagnostic.File == file && diagnostic.Path == path),
            string.Join(Environment.NewLine, result.Diagnostics));
        CollectionAssert.AreEqual(result.Diagnostics.OrderBy(d => d.File, StringComparer.Ordinal)
            .ThenBy(d => d.Path, StringComparer.Ordinal).ToArray(), result.Diagnostics.ToArray());
    }
}
