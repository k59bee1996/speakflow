namespace Speakflow.Data.Entities;

public sealed class UserFact
{
    public Guid UserId { get; set; }
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}
