using ProfAlan.Domain.Grammars;
using ProfAlan.Domain.Regular;

namespace ProfAlan.Domain.Problems;

/// <summary>A trusted answer written as a regular expression or a grammar, used to tell which strings belong to L.</summary>
public static class ReferenceAnswer
{
    /// <summary>The membership test described by the reference, or null with the reason when it cannot be read.</summary>
    public static Func<string, bool>? Oracle(string reference, out string? error)
    {
        error = null;
        reference = reference.Trim();
        if (reference.Length == 0)
        {
            error = "There is no answer key.";
            return null;
        }
        if (reference.Contains("->") || reference.Contains('→'))
        {
            try
            {
                var grammar = ContextFreeGrammar.Parse(reference);
                return w => EarleyRecognizer.Accepts(grammar, w);
            }
            catch (GrammarSyntaxException ex)
            {
                error = ex.Message;
                return null;
            }
        }
        if (RegexParser.TryParse(reference, out var regex, out var regexError))
        {
            return EpsilonNfa.FromRegex(regex!).Accepts;
        }
        error = regexError;
        return null;
    }

    /// <summary>The minimal DFA when the reference is a regular expression, so answers can be compared exactly.</summary>
    public static Dfa? RegularForm(string reference, string alphabet) =>
        RegexParser.TryParse(reference.Trim(), out var regex, out _) && !reference.Contains('→')
            ? Dfa.Determinize(EpsilonNfa.FromRegex(regex!), alphabet).Dfa.Minimize()
            : null;
}
