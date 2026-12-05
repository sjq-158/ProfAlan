namespace ProfAlan.Features.Classes.Models;

public sealed class ClassAnswer
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid QuestionId { get; set; }
    public Guid ClassId { get; set; }
    public string StudentId { get; set; } = "";
    public string StudentName { get; set; } = "";
    public string Answer { get; set; } = "";
    public DateTimeOffset SubmittedAt { get; set; } = DateTimeOffset.UtcNow;
    public bool? IsCorrect { get; set; }
    public int? PointsAwarded { get; set; }
    public string Feedback { get; set; } = "";
    public DateTimeOffset? CheckedAt { get; set; }

    public bool IsChecked => CheckedAt is not null;
}

public sealed record AnswerCheck(bool IsCorrect, int Points, string Feedback);

public sealed record QuestionDraft(string Title, string Prompt, ProfAlan.Domain.Problems.AnswerKind AnswerKind, string Alphabet, string AnswerKey);
