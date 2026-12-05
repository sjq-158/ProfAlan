namespace ProfAlan.Features.Tutorials.Models;

public sealed record Example(string Caption, IReadOnlyList<string> Lines);

public sealed record Lesson(string Heading, IReadOnlyList<string> Paragraphs, Example? Example = null);

public sealed record CheckQuestion(string Prompt, IReadOnlyList<string> Options, int Answer, string Why);

public sealed record Tutorial(
    string Slug,
    int Number,
    string Title,
    string Icon,
    string Summary,
    string Intro,
    IReadOnlyList<Lesson> Lessons,
    IReadOnlyList<CheckQuestion> Questions,
    string PlaygroundKind);

public sealed record Subtopic(
    string TopicSlug,
    string Code,
    string Title,
    IReadOnlyList<string> Paragraphs,
    Example? Example,
    string Demo,
    IReadOnlyList<CheckQuestion> Questions)
{
    public string Anchor => Code.Length > 0 ? Code.ToLowerInvariant() : Demo;
    public string Heading => Code.Length > 0 ? $"{Code} · {Title}" : Title;
}
