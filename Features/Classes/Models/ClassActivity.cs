namespace ProfAlan.Features.Classes.Models;

public sealed class ClassActivity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ClassId { get; set; }
    public int Position { get; set; }
    public string Title { get; set; } = "";
    public string Instructions { get; set; } = "";
    // When answers stop being accepted; null keeps the activity open.
    public DateTimeOffset? DueAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public bool IsClosed => DueAt is { } due && due <= DateTimeOffset.UtcNow;

    public ClassActivity Copy() => (ClassActivity)MemberwiseClone();
}
