namespace ProfAlan.Features.Classes.Models;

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
