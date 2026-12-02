using ProfAlan.Domain.Automata;
using ProfAlan.Domain.Grammars;
using ProfAlan.Domain.Languages;
using ProfAlan.Domain.Regular;

namespace ProfAlan.Domain.Problems;

/// <summary>One of the fourteen lessons, L1 to L14.</summary>
public sealed record Lesson(string Code, string Title, string TopicSlug);

/// <summary>
/// A practice problem from the review notes. The language is given by a rule (regular languages)
/// or a membership test (the rest), so any correct answer is accepted, not only the one in the notes.
/// </summary>
public sealed record SampleProblem
{
    public required string Id { get; init; }
    public required string Lesson { get; init; }
    public required string Statement { get; init; }
    public required AnswerKind Answer { get; init; }
    public string Alphabet { get; init; } = "ab";
    public string Source { get; init; } = "Review notes";

    /// <summary>The language as a rule, for regular languages.</summary>
    public LanguageRule? Rule { get; init; }

    /// <summary>The membership test for languages that are not given by a rule.</summary>
    public Func<string, bool>? Member { get; init; }

    /// <summary>A model answer in text: a regular expression, a grammar or a written explanation.</summary>
    public string? ModelAnswer { get; init; }

    /// <summary>The diagram the problem starts from, for conversion problems (NFA to DFA, DFA to regex, …).</summary>
    public Func<Automaton>? Given { get; init; }

    /// <summary>The expression the problem starts from (regex to NFA).</summary>
    public string? GivenRegex { get; init; }

    public bool Contains(string w) => Rule?.Contains(w) ?? Member?.Invoke(w) ?? false;

    public Dfa? RegularDfa() => Rule?.ToDfa() ?? (GivenRegex is { } r ? Dfa.FromRegex(r, Alphabet) : Given is { } g && g().Kind is MachineKind.Dfa or MachineKind.Nfa ? Dfa.FromAutomaton(g()).Minimize() : null);

    public CheckResult Check(string answer) => Answer == AnswerKind.Text
        ? new CheckResult(false, "Written answers are read by your teacher. Compare yours with the model answer.")
        : AnswerChecker.Check(Answer, answer, Alphabet, Contains, RegularDfa());

    /// <summary>A model diagram for diagram answers, built from the language when it is regular.</summary>
    public Automaton? ModelDiagram()
    {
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
