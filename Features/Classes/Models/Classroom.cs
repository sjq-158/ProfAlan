namespace ProfAlan.Features.Classes.Models;

public sealed class Classroom
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string JoinCode { get; set; } = "";
    public string? InstructorId { get; set; }
    public string InstructorName { get; set; } = "";
    public int MemberCount { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed record ClassMember(string StudentId, string StudentName, DateTimeOffset JoinedAt);

public sealed class ClassroomException(string message) : Exception(message);
