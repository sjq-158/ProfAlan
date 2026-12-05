using ProfAlan.Domain.Problems;

namespace ProfAlan.Features.Classes.Models;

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

    public string Topic { get; set; } = "L2";
    public bool IsPublished { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public Lesson TopicLesson => SampleProblemLibrary.Lessons.FirstOrDefault(l => l.Code == Topic) ?? SampleProblemLibrary.Lessons[0];

    public ClassQuestion Copy() => (ClassQuestion)MemberwiseClone();
}

public sealed record AnswerKey(Guid QuestionId, string Text);
