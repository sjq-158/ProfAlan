using ProfAlan.Domain.Automata;
using ProfAlan.Domain.Grammars;
using ProfAlan.Domain.Languages;
using ProfAlan.Domain.Regular;

namespace ProfAlan.Domain.Problems;

public sealed record Lesson(string Code, string Title, string TopicSlug);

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

public sealed record SampleProblem
{
    public required string Id { get; init; }
    public required string Lesson { get; init; }

    public required string Title { get; init; }

    public required string Statement { get; init; }
    public required AnswerKind Answer { get; init; }
    public Difficulty Difficulty { get; init; } = Difficulty.Beginner;
    public string Alphabet { get; init; } = "ab";
    public string Source { get; init; } = "Review notes";

    public LanguageRule? Rule { get; init; }

    public Func<string, bool>? Member { get; init; }

    public Func<string, string?>? Output { get; init; }

    public string? ModelAnswer { get; init; }

    public Func<Automaton>? Given { get; init; }

    public string? GivenRegex { get; init; }

    public Func<Automaton>? Model { get; init; }

    private Dfa? regular;

    public bool Contains(string w) => Rule?.Contains(w) ?? Member?.Invoke(w) ?? (regular ??= RegularDfa())?.Accepts(w) ?? false;

    public Dfa? RegularDfa() => Rule?.ToDfa() ?? (GivenRegex is { } r ? Dfa.FromRegex(r, Alphabet) : Given is { } g && g().Kind is MachineKind.Dfa or MachineKind.Nfa ? Dfa.FromAutomaton(g()).Minimize() : null);

    public CheckResult Check(string answer) => Answer == AnswerKind.Text
        ? new CheckResult(false, "Written answers are read by your teacher. Compare yours with the model answer.")
        : Output is { } output
            ? AnswerChecker.CheckOutput(answer, Alphabet, output)
            : AnswerChecker.Check(Answer, answer, Alphabet, Contains, RegularDfa());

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

    public Automaton? ModelDiagram()
    {
        if (Model is { } model) return model();
        if (Answer == AnswerKind.Nfa && Rule is not null && StringNfa(Rule) is { } nfa) return nfa;
        if (Answer == AnswerKind.Nfa && Rule is null && GivenRegex is { } regex)
        {
            var fromRegex = EpsilonNfa.FromRegex(RegexParser.Parse(regex)).ToStringNfa(Alphabet);
            fromRegex.Name = "Model NFA";
            return fromRegex;
        }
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

    // Arrows read whole strings; negations and other DFA-only logic fall back to single symbols.
    private static Automaton? StringNfa(LanguageRule rule)
    {
        try
        {
            var nfa = RuleNfa.Build(rule);
            nfa.Name = "Model NFA";
            return nfa;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }
}
