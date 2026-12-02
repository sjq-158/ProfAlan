namespace ProfAlan.Features.Classes.Models;

/// <summary>
/// A student's answer to a class question. It waits for the teacher, who marks it correct or
/// incorrect and awards points; once checked, the student can no longer change it.
/// </summary>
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

/// <summary>What the teacher decides about one answer.</summary>
public sealed record AnswerCheck(bool IsCorrect, int Points, string Feedback);

/// <summary>A question prepared elsewhere (for example drafted with AI) and handed to the question editor.</summary>
public sealed record QuestionDraft(string Title, string Prompt, ProfAlan.Domain.Problems.AnswerKind AnswerKind, string Alphabet, string AnswerKey);
