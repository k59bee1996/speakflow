namespace Speakflow.Api.Features;

internal sealed record LessonProgressSnapshot(int[] CompletedNumbers, int Total, int? NextNumber);

internal sealed class LessonProgress(int[] catalog, IEnumerable<string> savedChecks)
{
    public const int PartCount = 5;
    private static readonly int[] Parts = Enumerable.Range(1, PartCount).ToArray();
    private readonly HashSet<string> checks = new(savedChecks, StringComparer.Ordinal);

    public bool Contains(int number) => Array.BinarySearch(catalog, number) >= 0;
    public bool IsComplete(int number) =>
        checks.Contains(Key(number, null)) || Parts.All(part => checks.Contains(Key(number, part)));
    public bool CanPractice(int number) => IsComplete(number) || number == NextNumber();
    public int[] CompletedParts(int number) => Parts.Where(part => checks.Contains(Key(number, part))).ToArray();
    public bool Record(int number, int? part) => checks.Add(Key(number, part));
    public string[] SavedChecks() => checks.ToArray();

    public LessonProgressSnapshot Snapshot() =>
        new(catalog.Where(IsComplete).ToArray(), catalog.Length, NextNumber());

    private int? NextNumber() => catalog.Where(number => !IsComplete(number)).Select(number => (int?)number).FirstOrDefault();

    private static string Key(int number, int? part) =>
        FormattableString.Invariant($"lesson-progress:{number}:{part ?? 0}");
}
