namespace ProfAlan.Features.Classes.Models;

/// <summary>A set of questions in a class. The teacher creates an activity first, then adds its questions.</summary>
public sealed class ClassActivity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ClassId { get; set; }
    public int Position { get; set; }
    public string Title { get; set; } = "";
    public string Instructions { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public ClassActivity Copy() => (ClassActivity)MemberwiseClone();
}
