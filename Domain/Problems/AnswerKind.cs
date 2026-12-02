using ProfAlan.Domain.Automata;

namespace ProfAlan.Domain.Problems;

/// <summary>What a student hands in: a diagram, a regular expression, a grammar, or a written answer.</summary>
public enum AnswerKind
{
    Dfa,
    Nfa,
    Pda,
    Turing,
    Regex,
    Grammar,
    RegularGrammar,
    Text
}

public static class AnswerKinds
{
    public static string Label(this AnswerKind kind) => kind switch
    {
        AnswerKind.Dfa => "DFA",
        AnswerKind.Nfa => "NFA",
        AnswerKind.Pda => "PDA",
        AnswerKind.Turing => "Turing machine",
        AnswerKind.Regex => "Regular expression",
        AnswerKind.Grammar => "Context-free grammar",
        AnswerKind.RegularGrammar => "Regular grammar",
        _ => "Written answer"
    };

    public static MachineKind? Machine(this AnswerKind kind) => kind switch
    {
        AnswerKind.Dfa => MachineKind.Dfa,
        AnswerKind.Nfa => MachineKind.Nfa,
        AnswerKind.Pda => MachineKind.Pda,
        AnswerKind.Turing => MachineKind.Turing,
        _ => null
    };

    public static bool IsDiagram(this AnswerKind kind) => kind.Machine() is not null;

    /// <summary>Answers whose language can be tested on strings; a written answer can only be read.</summary>
    public static bool IsTestable(this AnswerKind kind) => kind != AnswerKind.Text;
}
