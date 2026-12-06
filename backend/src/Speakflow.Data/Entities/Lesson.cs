namespace Speakflow.Data.Entities;

public sealed class Lesson
{
    public Guid Id { get; set; }
    public int Number { get; set; }
    public int StageNumber { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Kind { get; set; } = string.Empty;
    public string TalkType { get; set; } = string.Empty;
    public string ContentJson { get; set; } = string.Empty;
    public string ContentHash { get; set; } = string.Empty;
    public int ContentVersion { get; set; }
}
