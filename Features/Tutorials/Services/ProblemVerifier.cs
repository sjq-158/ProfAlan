using ProfAlan.Domain.Automata;
using ProfAlan.Domain.Problems;
using ProfAlan.Features.Classes.Models;
using ProfAlan.Features.Tutorials.Models;

namespace ProfAlan.Features.Tutorials.Services;

public sealed record VerifiedProblem(
    QuestionDraft Draft,
    IReadOnlyList<GeneratedCase> Cases,
    string Hint,
    IReadOnlyList<string> Notes,
    bool ReferenceParsed,
    IReadOnlySet<string> Disagreements)
{
    /// <summary>The reference answer parses and agrees with every expected verdict.</summary>
    public bool IsVerified => ReferenceParsed && Disagreements.Count == 0;
}

/// <summary>
/// Never trusts the model blindly. Example strings outside Σ and duplicates are dropped, then every
/// expected verdict is checked against the reference answer. When the two disagree it is not
/// known which one is wrong, so nothing is overwritten: the problem is reported as unverified.
/// </summary>
public static class ProblemVerifier
{
    public static VerifiedProblem Verify(GeneratedProblem generated, AnswerKind kind)
    {
        var notes = new List<string>();
        var alphabet = new string(generated.Alphabet.Where(c => !char.IsWhiteSpace(c) && c != ',' && !Symbols.IsReserved(c)).Distinct().ToArray());
        if (alphabet.Length == 0) alphabet = "ab";

        var cases = new List<GeneratedCase>();
        var dropped = 0;
        foreach (var c in generated.TestCases)
        {
            var input = Symbols.IsEmpty(c.Input) ? "" : c.Input.Trim();
            if (input.Any(ch => !alphabet.Contains(ch)) || cases.Any(existing => existing.Input == input))
            {
                dropped++;
                continue;
            }
            cases.Add(c with { Input = input });
        }
        if (dropped > 0) notes.Add($"Dropped {dropped} example string(s) that were duplicates or used symbols outside Σ.");

        var disagreements = new HashSet<string>();
        var oracle = ReferenceAnswer.Oracle(generated.ReferenceAnswer, out _);
        if (oracle is null)
        {
            notes.Add("The reference answer could not be parsed, so the expected verdicts could not be checked.");
        }
        else
        {
            foreach (var c in cases.Where(c => oracle(c.Input) != c.Accept)) disagreements.Add(c.Input);
            notes.Add(disagreements.Count == 0
                ? "Every expected verdict agrees with the reference answer."
                : $"The reference answer disagrees with {disagreements.Count} expected verdict(s), marked below. Review them before using this problem.");
        }

        var draft = new QuestionDraft(generated.Title.Trim(), generated.Prompt.Trim(), kind, alphabet, generated.ReferenceAnswer.Trim());
        return new VerifiedProblem(draft, cases, generated.Hint, notes, oracle is not null, disagreements);
    }
}
