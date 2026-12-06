using System.Text.Json;
using System.Text.Json.Nodes;

namespace Speakflow.Tests;

internal sealed class LessonContentFixtures : IDisposable
{
    public string DirectoryPath { get; } = Directory.CreateTempSubdirectory("speakflow-lessons-").FullName;

    public static JsonObject Lesson(int number = 1, int stage = 1) => new()
    {
        ["number"] = number,
        ["stage"] = stage,
        ["title"] = "Fixture {{company}}",
        ["goal"] = "Goal",
        ["kind"] = "normal",
        ["talkType"] = "fluency",
        ["shadowing"] = new JsonArray(Enumerable.Range(1, 5).Select(index => new JsonObject
        {
            ["text"] = $"Sentence {index}",
            ["note"] = "Note",
        }).ToArray()),
        ["cards"] = new JsonArray(Enumerable.Range(1, 5).Select(index => Card($"card-{index}")).ToArray()),
        ["talk"] = new JsonObject
        {
            ["prompt"] = "Prompt",
            ["context"] = "Context",
            ["steps"] = new JsonArray(Enumerable.Range(1, 4).Select(index => new JsonObject
            {
                ["name"] = $"Step {index}",
                ["sample"] = "Sample",
                ["keywords"] = new JsonArray("keyword"),
            }).ToArray()),
        },
        ["qa"] = new JsonObject
        {
            ["prompt"] = "Prompt",
            ["questions"] = new JsonArray("Q1", "Q2", "Q3", "Q4", "Q5"),
        },
        ["journal"] = new JsonArray("Q1", "Q2"),
    };

    public static JsonObject Card(string key) => new()
    {
        ["key"] = key,
        ["frontEn"] = "Front",
        ["back"] = "Back",
        ["hintVi"] = "Hint",
    };

    public static JsonObject Review(int number = 2, params int[] references)
    {
        var lesson = Lesson(number);
        lesson["kind"] = "review";
        lesson["talkType"] = "accuracy";
        lesson["talk"] = new JsonArray(references.Select(number => JsonValue.Create(number)).ToArray());
        return lesson;
    }

    public static JsonObject Stage(int number = 1) => new()
    {
        ["number"] = number,
        ["title"] = $"Stage {number}",
        ["goal"] = "Stage goal",
    };

    public void WriteStages(params JsonObject[] stages) => Write("stages.json", new JsonArray(stages));
    public void WriteLesson(int number, JsonObject? lesson = null) => Write($"L{number:000}.json", lesson ?? Lesson(number));

    public void Write(string file, JsonNode value) => WriteRaw(file, value.ToJsonString(JsonSerializerOptions.Web));

    public void WriteRaw(string file, string text)
    {
        var path = Path.Combine(DirectoryPath, file);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    public void Dispose() => Directory.Delete(DirectoryPath, recursive: true);
}
