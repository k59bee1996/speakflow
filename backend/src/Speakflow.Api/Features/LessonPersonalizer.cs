using System.Text.Json.Nodes;
using Speakflow.Api.Content;

namespace Speakflow.Api.Features;

public static class LessonPersonalizer
{
    public static JsonNode Personalize(JsonNode source, IReadOnlyDictionary<string, string> facts) =>
        ReplaceValues(source.DeepClone(), facts)!;

    private static JsonNode? ReplaceValues(JsonNode? node, IReadOnlyDictionary<string, string> facts)
    {
        switch (node)
        {
            case JsonObject obj:
                foreach (var (key, value) in obj.ToArray())
                {
                    var replacement = ReplaceValues(value, facts);
                    if (!ReferenceEquals(replacement, value))
                        obj[key] = replacement;
                }
                break;

            case JsonArray array:
                for (var index = 0; index < array.Count; index++)
                {
                    var value = array[index];
                    var replacement = ReplaceValues(value, facts);
                    if (!ReferenceEquals(replacement, value))
                        array[index] = replacement;
                }
                break;

            case JsonValue value when value.TryGetValue<string>(out var text):
                var resolved = LessonTokens.TokenPattern().Replace(text, match =>
                {
                    var key = match.Groups[1].Value;
                    return LessonTokens.IsAllowed(key) && facts.TryGetValue(key, out var fact) ? fact : match.Value;
                });
                return resolved == text ? value : JsonValue.Create(resolved);
        }

        return node;
    }
}
