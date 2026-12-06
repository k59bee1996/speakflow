using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Speakflow.Api.Content;

public sealed record ContentDiagnostic(string File, string Path, string Message)
{
    public override string ToString() => $"{File}: {Path}: {Message}";
}

public sealed record ValidatedStage(int Number, string Title, string Goal);
public sealed record ValidatedLesson(int Number, int Stage, string Title, string Kind, string TalkType, CanonicalContentJson Content);
public sealed record ValidatedContentSet(ImmutableArray<ValidatedStage> Stages, ImmutableArray<ValidatedLesson> Lessons);
public sealed record ContentValidationResult(ValidatedContentSet? Content, ImmutableArray<ContentDiagnostic> Diagnostics)
{
    public bool IsValid => Content is not null && Diagnostics.IsEmpty;
}

public static class LessonContentValidator
{
    private const string StageFile = "stages.json";
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    public static ContentValidationResult Validate(string directory)
    {
        string root;
        string[] paths;
        try
        {
            root = Path.GetFullPath(directory);
            paths = Directory.GetFiles(root, "*", SearchOption.AllDirectories);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return new(null, [new("$", "$", "Không thể đọc thư mục nội dung.")]);
        }

        var errors = new List<ContentDiagnostic>();
        var stages = new List<ValidatedStage>();
        var lessons = new List<ValidatedLesson>();
        var reviewReferences = new List<ReviewReference>();
        var stageNumbers = new HashSet<int>();
        var lessonNumbers = new HashSet<int>();
        var hasMetadata = false;
        var lessonFileCount = 0;
        foreach (var path in paths.Order(StringComparer.Ordinal))
        {
            var file = Path.GetRelativePath(root, path).Replace('\\', '/');
            if (!file.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                continue;

            var source = new Source(file, errors);
            if (file == StageFile)
            {
                hasMetadata = true;
                using var document = source.Read(path);
                if (document is not null)
                    ReadStages(document.RootElement, source, stageNumbers, stages);
                continue;
            }

            if (!TryReadLessonFileNumber(file, out var fileNumber))
            {
                source.Error("$", "Tên hoặc vị trí tệp JSON không hợp lệ.");
                continue;
            }

            lessonFileCount++;
            using var lessonDocument = source.Read(path);
            if (lessonDocument is null)
                continue;

            var lesson = ReadLesson(lessonDocument.RootElement, fileNumber, source, lessonNumbers, reviewReferences);
            if (lesson is not null)
                lessons.Add(lesson);
        }

        if (!hasMetadata)
            errors.Add(new(StageFile, "$", "Thiếu tệp thông tin các chặng."));
        if (lessonFileCount == 0)
            errors.Add(new("$", "$", "Cần ít nhất một tệp bài học."));

        foreach (var lesson in lessons)
            if (!stageNumbers.Contains(lesson.Stage))
                errors.Add(new($"L{lesson.Number:000}.json", "$.stage", "Chặng này không có trong stages.json."));

        foreach (var reference in reviewReferences)
            if (!lessonNumbers.Contains(reference.Target))
                errors.Add(new(reference.File, reference.Path, "Bài học được tham chiếu không có trong bộ nội dung."));

        if (errors.Count > 0)
            return new(null, errors.OrderBy(error => error.File, StringComparer.Ordinal)
                .ThenBy(error => error.Path, StringComparer.Ordinal).ToImmutableArray());

        return new(new(stages.OrderBy(stage => stage.Number).ToImmutableArray(),
            lessons.OrderBy(lesson => lesson.Number).ToImmutableArray()), []);
    }

    private static bool TryReadLessonFileNumber(string file, out int number)
    {
        number = 0;
        return file.Length == 9 && file[0] == 'L' && file.EndsWith(".json", StringComparison.Ordinal)
            && !file.AsSpan(1, 3).ContainsAnyExceptInRange('0', '9')
            && int.TryParse(file.AsSpan(1, 3), NumberStyles.None, CultureInfo.InvariantCulture, out number)
            && number is >= 1 and <= 84;
    }

    private static void ReadStages(JsonElement root, Source source, HashSet<int> seen, List<ValidatedStage> stages)
    {
        foreach (var (item, path) in source.Array(root, "$", 1))
        {
            if (!source.Object(item, path, "number", "title", "goal"))
                continue;

            var number = source.Integer(Source.Get(item, "number"), path + ".number", 1, 12);
            var title = source.Text(Source.Get(item, "title"), path + ".title");
            var goal = source.Text(Source.Get(item, "goal"), path + ".goal");
            if (number is not int stageNumber)
                continue;
            if (!seen.Add(stageNumber))
                source.Error(path + ".number", "Số chặng bị trùng.");
            if (title is not null && goal is not null)
                stages.Add(new(stageNumber, title, goal));
        }
    }

    private static ValidatedLesson? ReadLesson(JsonElement root, int filenameNumber, Source source,
        HashSet<int> seen, List<ReviewReference> references)
    {
        var initialErrors = source.ErrorCount;
        source.ScanTokens(root, "$");
        if (!source.Object(root, "$", "number", "stage", "title", "goal", "kind", "talkType", "shadowing", "cards", "talk", "qa", "journal"))
            return null;

        var number = source.Integer(Source.Get(root, "number"), "$.number", 1, 84);
        var stage = source.Integer(Source.Get(root, "stage"), "$.stage", 1, 12);
        var title = source.Text(Source.Get(root, "title"), "$.title");
        source.Text(Source.Get(root, "goal"), "$.goal");
        var kind = source.Choice(Source.Get(root, "kind"), "$.kind", "normal", "review");
        var talkType = source.Choice(Source.Get(root, "talkType"), "$.talkType", "fluency", "accuracy");

        if (number is int lessonNumber)
        {
            if (lessonNumber != filenameNumber)
                source.Error("$.number", "Số bài học phải khớp với tên tệp.");
            if (!seen.Add(lessonNumber))
                source.Error("$.number", "Số bài học bị trùng.");
        }

        ReadShadowing(Source.Get(root, "shadowing"), source);
        ReadCards(Source.Get(root, "cards"), source);
        ReadTalk(Source.Get(root, "talk"), kind, number, source, references);
        ReadQa(Source.Get(root, "qa"), source);
        source.TextArray(Source.Get(root, "journal"), "$.journal", 2, 2);

        if (source.ErrorCount != initialErrors)
            return null;
        return new(number!.Value, stage!.Value, title!, kind!, talkType!, CanonicalContentJson.Create(root));
    }

    private static void ReadShadowing(JsonElement value, Source source)
    {
        foreach (var (item, path) in source.Array(value, "$.shadowing", 5, 5))
        {
            if (!source.Object(item, path, "text", "note"))
                continue;
            source.Text(Source.Get(item, "text"), path + ".text");
            source.Text(Source.Get(item, "note"), path + ".note");
        }
    }

    private static void ReadCards(JsonElement value, Source source)
    {
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (card, path) in source.Array(value, "$.cards", 5, 7))
        {
            if (!source.Object(card, path, "key", "frontEn", "back", "hintVi"))
                continue;
            var key = source.Text(Source.Get(card, "key"), path + ".key");
            if (key is not null && !keys.Add(key))
                source.Error(path + ".key", "Khóa thẻ bị trùng.");
            source.Text(Source.Get(card, "frontEn"), path + ".frontEn");
            source.Text(Source.Get(card, "back"), path + ".back");
            source.Text(Source.Get(card, "hintVi"), path + ".hintVi");
        }
    }

    private static void ReadTalk(JsonElement talk, string? kind, int? number, Source source,
        List<ReviewReference> references)
    {
        if (kind == "review" && talk.ValueKind == JsonValueKind.Array)
        {
            ReadReviewReferences(talk, number, source, references);
            return;
        }

        if (!source.Object(talk, "$.talk", "prompt", "context", "steps"))
            return;
        source.Text(Source.Get(talk, "prompt"), "$.talk.prompt");
        source.Text(Source.Get(talk, "context"), "$.talk.context");
        foreach (var (step, path) in source.Array(Source.Get(talk, "steps"), "$.talk.steps", 4, 4))
        {
            if (!source.Object(step, path, "name", "sample", "keywords"))
                continue;
            source.Text(Source.Get(step, "name"), path + ".name");
            source.Text(Source.Get(step, "sample"), path + ".sample");
            source.TextArray(Source.Get(step, "keywords"), path + ".keywords", 1);
        }
    }

    private static void ReadReviewReferences(JsonElement talk, int? number, Source source, List<ReviewReference> references)
    {
        var seen = new HashSet<int>();
        foreach (var (item, path) in source.Array(talk, "$.talk", 1))
        {
            if (source.Integer(item, path, 1, 84) is not int target)
                continue;
            if (!seen.Add(target))
                source.Error(path, "Tham chiếu bài học bị trùng.");
            if (target >= number)
                source.Error(path, "Chỉ được tham chiếu bài học có số nhỏ hơn bài ôn tập.");
            references.Add(new(source.File, path, target));
        }
    }

    private static void ReadQa(JsonElement qa, Source source)
    {
        if (!source.Object(qa, "$.qa", "prompt", "questions"))
            return;
        source.Text(Source.Get(qa, "prompt"), "$.qa.prompt");
        source.TextArray(Source.Get(qa, "questions"), "$.qa.questions", 5, 5);
    }

    private sealed record ReviewReference(string File, string Path, int Target);

    private sealed class Source(string file, List<ContentDiagnostic> errors)
    {
        public string File => file;
        public int ErrorCount => errors.Count;
        public void Error(string path, string message) => errors.Add(new(file, path, message));

        public JsonDocument? Read(string path)
        {
            try
            {
                ReadOnlySpan<byte> bytes = System.IO.File.ReadAllBytes(path);
                if (bytes.StartsWith(Encoding.UTF8.Preamble))
                    bytes = bytes[Encoding.UTF8.Preamble.Length..];
                return JsonDocument.Parse(StrictUtf8.GetString(bytes));
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or DecoderFallbackException or JsonException)
            {
                Error("$", "Không thể đọc tệp hoặc nội dung JSON không hợp lệ.");
                return null;
            }
        }

        public static JsonElement Get(JsonElement value, string key)
        {
            try
            {
                return value.TryGetProperty(key, out var property) ? property : default;
            }
            catch (InvalidOperationException)
            {
                // Object has already diagnosed an invalidly encoded property name.
                return default;
            }
        }

        public bool Object(JsonElement value, string path, params string[] fields)
        {
            if (value.ValueKind == JsonValueKind.Undefined)
                return false;
            if (value.ValueKind != JsonValueKind.Object)
            {
                Error(path, "Giá trị phải là một đối tượng.");
                return false;
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in value.EnumerateObject())
            {
                if (!TryReadPropertyName(property, path, out var name))
                    continue;
                if (!seen.Add(name))
                    Error(path + "." + name, "Thuộc tính bị trùng.");
                if (!fields.Contains(name, StringComparer.Ordinal))
                    Error(path + "." + name, "Thuộc tính không được hỗ trợ.");
            }


            foreach (var field in fields)
            {
                if (seen.Contains(field))
                    continue;
                Error(path + "." + field, "Thiếu thuộc tính bắt buộc.");

            }
            return true;
        }

        public IEnumerable<(JsonElement Item, string Path)> Array(JsonElement value, string path, int min, int? max = null)
        {
            if (value.ValueKind == JsonValueKind.Undefined)
                yield break;
            if (value.ValueKind != JsonValueKind.Array)
            {
                Error(path, "Giá trị phải là một danh sách.");
                yield break;
            }

            var count = value.GetArrayLength();
            if (count < min || count > max)
            {
                var message = max switch
                {
                    null => $"Cần ít nhất {min} phần tử.",
                    _ when max == min => $"Cần đúng {min} phần tử.",
                    _ => $"Cần từ {min} đến {max} phần tử.",
                };
                Error(path, message);
            }

            var index = 0;
            foreach (var item in value.EnumerateArray())
                yield return (item, $"{path}[{index++}]");
        }

        public int? Integer(JsonElement value, string path, int min, int max)
        {
            if (value.ValueKind == JsonValueKind.Undefined)
                return null;
            if (CanonicalContentJson.TryReadInteger(value, out var number) && number >= min && number <= max)
                return number;
            Error(path, $"Giá trị phải là số nguyên từ {min} đến {max}.");
            return null;
        }

        public string? Text(JsonElement value, string path)
        {
            if (value.ValueKind == JsonValueKind.Undefined)
                return null;
            if (value.ValueKind == JsonValueKind.String)
            {
                var text = ReadString(value, path);
                if (text is null || !string.IsNullOrWhiteSpace(text))
                    return text;
            }
            Error(path, "Cần văn bản có nội dung.");
            return null;
        }

        public string? Choice(JsonElement value, string path, params string[] choices)
        {
            var text = Text(value, path);
            if (text is null || choices.Contains(text, StringComparer.Ordinal))
                return text;
            Error(path, $"Giá trị phải là một trong các lựa chọn: {string.Join(", ", choices)}.");
            return null;
        }

        public void TextArray(JsonElement value, string path, int min, int? max = null)
        {
            foreach (var (item, itemPath) in Array(value, path, min, max))
                Text(item, itemPath);
        }

        public void ScanTokens(JsonElement value, string path)
        {
            switch (value.ValueKind)
            {
                case JsonValueKind.Object:
                    foreach (var property in value.EnumerateObject())
                        if (TryReadPropertyName(property, path, out var name))
                            ScanTokens(property.Value, path + "." + name);
                    break;

                case JsonValueKind.Array:
                    var index = 0;
                    foreach (var item in value.EnumerateArray())
                        ScanTokens(item, $"{path}[{index++}]");
                    break;

                case JsonValueKind.String:
                    if (ReadString(value, path) is { } text)
                        CheckDelimiters(text, path);
                    break;
            }
        }

        private void CheckDelimiters(string text, string path)
        {
            // Each double brace starts or ends a token. A single brace is ordinary text.
            var remaining = text.AsSpan();
            for (var index = remaining.IndexOfAny('{', '}'); index >= 0; index = remaining.IndexOfAny('{', '}'))
            {
                remaining = remaining[index..];
                if (remaining.StartsWith("}}", StringComparison.Ordinal))
                {
                    Error(path, "Dấu đóng biến không có dấu mở.");
                    return;
                }
                if (!remaining.StartsWith("{{", StringComparison.Ordinal))
                {
                    remaining = remaining[1..];
                    continue;
                }

                var end = remaining.IndexOf("}}", StringComparison.Ordinal);
                if (end < 0 || remaining[2..end].Contains("{{", StringComparison.Ordinal))
                {
                    Error(path, "Cặp dấu ngoặc của biến không hợp lệ.");
                    return;
                }
                if (!LessonTokens.IsAllowed(remaining[2..end].ToString()))
                    Error(path, "Tên biến chưa được hỗ trợ hoặc sai định dạng.");
                remaining = remaining[(end + 2)..];
            }
        }

        private string? ReadString(JsonElement value, string path)
        {
            try
            {
                return value.GetString();
            }
            catch (InvalidOperationException)
            {
                Error(path, "Chuỗi JSON chứa ký tự Unicode không hợp lệ.");
                return null;
            }
        }

        private bool TryReadPropertyName(JsonProperty property, string path, out string name)
        {
            try
            {
                name = property.Name;
                return true;
            }
            catch (InvalidOperationException)
            {
                name = "";
                Error(path, "Tên thuộc tính JSON chứa ký tự Unicode không hợp lệ.");
                return false;
            }
        }
    }
}
