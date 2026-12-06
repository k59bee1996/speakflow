using System.Collections.Immutable;
using System.Text.RegularExpressions;

namespace Speakflow.Api.Content;

internal static partial class LessonTokens
{
    internal static ImmutableArray<string> Keys { get; } =
        ["company", "role", "years", "area", "previous", "project", "result", "goal"];

    internal static bool IsAllowed(string key) => Keys.Contains(key, StringComparer.Ordinal);

    [GeneratedRegex(@"\{\{([a-z]+)\}\}", RegexOptions.CultureInvariant)]
    internal static partial Regex TokenPattern();
}
