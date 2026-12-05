using ProfAlan.Domain.Problems;

namespace ProfAlan.Features.Classes.Models;

/// <summary>
/// A question in one of a class's activities, worth a set number of points. SampleId is kept only
/// for questions made from the sample problems before activities existed.
/// </summary>
public sealed class ClassQuestion
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ClassId { get; set; }
    public Guid? ActivityId { get; set; }
    public int Position { get; set; }
    public string Title { get; set; } = "";
    public string Prompt { get; set; } = "";
    public AnswerKind AnswerKind { get; set; } = AnswerKind.Dfa;
    public string Alphabet { get; set; } = "ab";
    public int Points { get; set; } = 10;
    public string? SampleId { get; set; }
    public bool IsPublished { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public SampleProblem? Sample => SampleProblemLibrary.Find(SampleId);

    public ClassQuestion Copy() => (ClassQuestion)MemberwiseClone();
}

/// <summary>The teacher's private answer key: a regular expression, a grammar, or notes. Students never receive it.</summary>
public sealed record AnswerKey(Guid QuestionId, string Text);
