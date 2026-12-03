using System.Text.Json;
using ProfAlan.Domain.Automata;
using ProfAlan.Domain.Grammars;
using ProfAlan.Domain.Regular;

namespace ProfAlan.Domain.Problems;

/// <summary>A string on which the answer and the language disagree.</summary>
public sealed record Mismatch(string Word, bool ShouldAccept, Verdict Got);

public sealed record CheckResult(bool Correct, string Summary, Mismatch? Mismatch = null, string? Error = null, bool Exhaustive = false);

/// <summary>
/// Runs a student's answer (a machine as JSON, a regular expression or a grammar) and compares it
/// with the language. Regular answers to regular problems are compared exactly; anything else is
/// compared on every string up to a length bound.
/// </summary>
public static class AnswerChecker
{
    public const int DefaultBound = 7;

    public sealed class AnswerException(string message) : Exception(message);

    /// <summary>Reads an answer and returns how it decides each string, or throws <see cref="AnswerException"/> when it is not well formed.</summary>
    public static Func<string, Verdict> Decider(AnswerKind kind, string answer)
    {
        switch (kind)
        {
            case AnswerKind.Regex:
                if (!RegexParser.TryParse(answer, out var regex, out var error)) throw new AnswerException($"Regular expression error: {error}");
                var nfa = EpsilonNfa.FromRegex(regex!);
                return w => nfa.Accepts(w) ? Verdict.Accepted : Verdict.Rejected;
            case AnswerKind.Grammar:
            case AnswerKind.RegularGrammar:
                var grammar = ParseGrammar(answer);
                if (kind == AnswerKind.RegularGrammar && RegularGrammar.FirstNonRegularRule(grammar) is { } rule)
                {
                    throw new AnswerException($"{rule} is not right-linear. A regular grammar only has rules A → wB or A → w.");
                }
                return w => EarleyRecognizer.Accepts(grammar, w) ? Verdict.Accepted : Verdict.Rejected;
            case AnswerKind.Text:
                throw new AnswerException("A written answer is checked by reading it.");
            default:
                var machine = ReadMachine(answer, kind);
                var engine = MachineEngines.For(machine);
                if (engine.Validate().FirstOrDefault(i => i.Severity == IssueSeverity.Error) is { } issue)
                {
                    throw new AnswerException($"Not a valid {kind.Label()}: {issue.Message}");
                }
                return w => engine.Run(w).Verdict;
        }
    }

    public static Automaton ReadMachine(string json, AnswerKind kind)
    {
        Automaton machine;
        try
        {
            machine = Automaton.FromJson(json);
        }
        catch (JsonException)
        {
            throw new AnswerException("The diagram could not be read.");
        }
        if (machine.Kind != kind.Machine()) throw new AnswerException($"This problem asks for a {kind.Label()}.");
        if (machine.States.Count == 0) throw new AnswerException("The diagram is empty.");
        return machine;
    }

    private static ContextFreeGrammar ParseGrammar(string text)
    {
        try
        {
            return ContextFreeGrammar.Parse(text);
        }
        catch (GrammarSyntaxException ex)
        {
            throw new AnswerException($"Grammar error on line {ex.Line}: {ex.Message}");
        }
    }

    /// <summary>Checks an answer against a language given by its membership test, and by a DFA when it is regular.</summary>
    public static CheckResult Check(AnswerKind kind, string answer, string alphabet, Func<string, bool> member, Dfa? regular = null, int bound = DefaultBound)
    {
        Func<string, Verdict> decide;
        try
        {
            decide = Decider(kind, answer);
        }
        catch (AnswerException ex)
        {
            return new CheckResult(false, ex.Message, Error: ex.Message);
        }

        if (regular is not null && ExactForm(kind, answer) is { } exact)
        {
            var reference = EpsilonNfa.FromAutomaton(regular.ToAutomaton());
            var difference = LanguageComparer.FindDifference(exact, reference, alphabet);
            return difference is null
                ? new CheckResult(true, "Correct: your answer describes exactly the same language.", Exhaustive: true)
                : Wrong(difference.Word, difference.InSecond, difference.InFirst ? Verdict.Accepted : Verdict.Rejected);
        }

        foreach (var w in Strings(alphabet, kind is AnswerKind.Turing or AnswerKind.Pda ? Math.Min(bound, 6) : bound))
        {
            var expected = member(w);
            var got = decide(w);
            if (got is not (Verdict.Accepted or Verdict.Rejected) || (got == Verdict.Accepted) != expected) return Wrong(w, expected, got);
        }
        return new CheckResult(true, $"Correct on every string up to length {bound}.");
    }

    /// <summary>
    /// Checks a Turing machine that computes a function: on every input the function accepts, the
    /// machine must halt with exactly the expected string left on the tape.
    /// </summary>
    public static CheckResult CheckOutput(string answer, string alphabet, Func<string, string?> output, int bound = DefaultBound)
    {
        IMachineEngine engine;
        try
        {
            var machine = ReadMachine(answer, AnswerKind.Turing);
            engine = MachineEngines.For(machine);
            if (engine.Validate().FirstOrDefault(i => i.Severity == IssueSeverity.Error) is { } issue)
            {
                throw new AnswerException($"Not a valid Turing machine: {issue.Message}");
            }
        }
        catch (AnswerException ex)
        {
            return new CheckResult(false, ex.Message, Error: ex.Message);
        }

        foreach (var w in Strings(alphabet, bound))
        {
            if (output(w) is not { } expected) continue;
            var result = engine.Run(w);
            if (result.Verdict is Verdict.DidNotHalt or Verdict.InvalidInput)
            {
                return new CheckResult(false, $"Not yet: on w = {Symbols.Show(w)} the machine {(result.Verdict == Verdict.DidNotHalt ? "does not halt" : "cannot run")}.");
            }
            var left = result.Path[^1].Tape.Trim(MachineSchema.Blank, Symbols.Blank);
            if (left != expected)
            {
                return new CheckResult(false, $"Not yet: on w = {Symbols.Show(w)} the tape should read #{expected}#, but it reads #{left}#.");
            }
        }
        return new CheckResult(true, $"Correct on every input up to length {bound}.");
    }

    private static CheckResult Wrong(string w, bool expected, Verdict got)
    {
        var shown = Symbols.Show(w);
        var what = got switch
        {
            Verdict.DidNotHalt => "does not halt",
            Verdict.InvalidInput => "cannot run it",
            Verdict.Accepted => "accepts it",
            _ => "rejects it"
        };
        return new CheckResult(false, $"Not yet: w = {shown} should be {(expected ? "accepted" : "rejected")}, but your answer {what}.", new Mismatch(w, expected, got));
    }

    /// <summary>A finite-automaton form of the answer when it has one, so the comparison can be exact.</summary>
    private static EpsilonNfa? ExactForm(AnswerKind kind, string answer) => kind switch
    {
        AnswerKind.Regex when RegexParser.TryParse(answer, out var regex, out _) => EpsilonNfa.FromRegex(regex!),
        AnswerKind.Dfa or AnswerKind.Nfa => EpsilonNfa.FromAutomaton(Automaton.FromJson(answer)),
        _ => null
    };

    /// <summary>Every string over Σ up to the given length, shortest first.</summary>
    public static IEnumerable<string> Strings(string alphabet, int maxLength)
    {
        var symbols = alphabet.Distinct().OrderBy(c => c).ToArray();
        var layer = new List<string> { "" };
        for (var length = 0; length <= maxLength; length++)
        {
            foreach (var w in layer) yield return w;
            layer = layer.SelectMany(w => symbols.Select(c => w + c)).ToList();
        }
    }
}
