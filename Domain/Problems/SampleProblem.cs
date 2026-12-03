using ProfAlan.Domain.Automata;
using ProfAlan.Domain.Grammars;
using ProfAlan.Domain.Languages;
using ProfAlan.Domain.Regular;

namespace ProfAlan.Domain.Problems;

/// <summary>One of the fourteen lessons of the course.</summary>
public sealed record Lesson(string Code, string Title, string TopicSlug);

/// <summary>One visible test: the input, and whether it should be accepted or the tape it should leave.</summary>
public sealed record ProblemTest(string Input, bool? Accept, string? Output)
{
    public string Expectation => Output is { } tape
        ? $"Should leave #{tape}# when the input is {Shown}."
        : Accept == true ? $"Should accept {Shown}." : $"Should reject {Shown}.";

    private string Shown => Input.Length == 0 ? "e (the empty string)" : Input;
}

public enum Difficulty
{
    Beginner,
    Intermediate,
    Advanced
}

/// <summary>
/// A practice problem from the review notes. The language is given by a rule (regular languages)
/// or a membership test (the rest), so any correct answer is accepted, not only the one in the notes.
/// A Turing machine that computes a function (such as unary addition) is checked by its output instead.
/// </summary>
public sealed record SampleProblem
{
    public required string Id { get; init; }
    public required string Lesson { get; init; }

    /// <summary>A short name for lists, such as "Starts with aa, ends with bb".</summary>
    public required string Title { get; init; }

    public required string Statement { get; init; }
    public required AnswerKind Answer { get; init; }
    public Difficulty Difficulty { get; init; } = Difficulty.Beginner;
    public string Alphabet { get; init; } = "ab";
    public string Source { get; init; } = "Review notes";

    /// <summary>The language as a rule, for regular languages.</summary>
    public LanguageRule? Rule { get; init; }

    /// <summary>The membership test for languages that are not given by a rule.</summary>
    public Func<string, bool>? Member { get; init; }

    /// <summary>For a Turing machine that computes: the inputs it must handle and the tape it must leave.</summary>
    public Func<string, string?>? Output { get; init; }

    /// <summary>A model answer in text: a regular expression, a grammar or a written explanation.</summary>
    public string? ModelAnswer { get; init; }

    /// <summary>The diagram the problem starts from, for conversion problems (NFA to DFA, DFA to regex, …).</summary>
    public Func<Automaton>? Given { get; init; }

    /// <summary>The expression the problem starts from (regex to NFA).</summary>
    public string? GivenRegex { get; init; }

    /// <summary>A model diagram drawn by hand, for machines the language cannot build on its own.</summary>
    public Func<Automaton>? Model { get; init; }

    private Dfa? regular;

    /// <summary>Membership by the rule, the membership test, or else the given expression or diagram.</summary>
    public bool Contains(string w) => Rule?.Contains(w) ?? Member?.Invoke(w) ?? (regular ??= RegularDfa())?.Accepts(w) ?? false;

    public Dfa? RegularDfa() => Rule?.ToDfa() ?? (GivenRegex is { } r ? Dfa.FromRegex(r, Alphabet) : Given is { } g && g().Kind is MachineKind.Dfa or MachineKind.Nfa ? Dfa.FromAutomaton(g()).Minimize() : null);

    public CheckResult Check(string answer) => Answer == AnswerKind.Text
        ? new CheckResult(false, "Written answers are read by your teacher. Compare yours with the model answer.")
        : Output is { } output
            ? AnswerChecker.CheckOutput(answer, Alphabet, output)
            : AnswerChecker.Check(Answer, answer, Alphabet, Contains, RegularDfa());

    /// <summary>
    /// Visible test cases for the workspace: the shortest strings in L and out of L, alternated, or
    /// for a computing machine the shortest inputs with the tape they should leave.
    /// </summary>
    public IReadOnlyList<ProblemTest> Tests(int count = 6)
    {
        if (Answer == AnswerKind.Text) return [];
        var strings = AnswerChecker.Strings(Alphabet, 6);
        if (Output is { } output)
        {
            return strings.Select(w => (Input: w, Expected: output(w))).Where(t => t.Expected is not null)
                .Take(count).Select(t => new ProblemTest(t.Input, null, t.Expected)).ToList();
        }

        var inside = strings.Where(Contains).Take(count / 2).ToList();
        var outside = strings.Where(w => !Contains(w)).Take(count - inside.Count).ToList();
        var tests = new List<ProblemTest>();
        for (var i = 0; i < Math.Max(inside.Count, outside.Count); i++)
        {
            if (i < inside.Count) tests.Add(new ProblemTest(inside[i], true, null));
            if (i < outside.Count) tests.Add(new ProblemTest(outside[i], false, null));
        }
        return tests;
    }

    /// <summary>A model diagram for diagram answers, built from the language when it is regular.</summary>
    public Automaton? ModelDiagram()
    {
        if (Model is { } model) return model();
        var dfa = RegularDfa();
        return (Answer, dfa) switch
        {
            (AnswerKind.Dfa, { } d) => d.ToAutomaton(MachineKind.Dfa, "Model DFA"),
            (AnswerKind.Nfa, { } d) => d.ToAutomaton(MachineKind.Nfa, "Model NFA (every DFA is an NFA)"),
            (AnswerKind.Pda, { } d) => DfaConversions.ToPda(d, "Model PDA"),
            (AnswerKind.Turing, { } d) => DfaConversions.ToTuringMachine(d, "Model Turing machine"),
            (AnswerKind.Pda, null) when ModelAnswer is { } grammar => GrammarToPda.Build(ContextFreeGrammar.Parse(grammar)),
            _ => null
        };
    }
}
