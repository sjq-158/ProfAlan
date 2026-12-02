namespace ProfAlan.Features.Tutorials.Models;

/// <summary>A worked example shown as numbered lines, like a code listing.</summary>
public sealed record Example(string Caption, IReadOnlyList<string> Lines);

public sealed record Lesson(string Heading, IReadOnlyList<string> Paragraphs, Example? Example = null);

/// <summary>A multiple-choice check; Answer is the index of the correct option.</summary>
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

/// <summary>
/// One lesson inside a topic, such as "L4 NFA to DFA", with its explanation, a short listing,
/// an interactive demo and a check question. Code is empty for an unnumbered lesson.
/// </summary>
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
