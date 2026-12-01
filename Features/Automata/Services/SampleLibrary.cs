using ProfAlan.Domain.Automata;

namespace ProfAlan.Features.Automata.Services;

public sealed record SampleMachine(string Id, string Title, string Language, Func<Automaton> Build)
{
    public MachineKind Kind => Build().Kind;
}

/// <summary>Worked examples, several taken from Lewis &amp; Papadimitriou.</summary>
public static class SampleLibrary
{
    public static readonly IReadOnlyList<SampleMachine> All =
    [
        new("dfa-a-bb", "Starts with a, ends with bb", "L = { w ∈ {a,b}* | w starts with a and ends with bb }", StartsWithAEndsWithBb),
        new("dfa-b-mod-3", "Number of b's divisible by 3", "L = { w ∈ {a,b}* | the number of b's in w is divisible by 3 }", BsDivisibleByThree),
        new("dfa-no-aba", "Does not contain aba", "L = { w ∈ {a,b}* | w does not contain aba as a substring }", NoAba),
        new("nfa-bba", "Contains bba", "L = { w ∈ {a,b}* | w contains bba as a substring }", ContainsBba),
        new("nfa-bab-or-aba", "Starts with bab or ends with aba", "L = { w ∈ {a,b}* | w starts with bab or ends with aba }", StartsBabOrEndsAba),
        new("pda-anbn", "aⁿbⁿ", "L = { aⁿbⁿ : n ≥ 0 }", AnBn),
        new("pda-wcwr", "wcwᴿ", "L = { wcwᴿ : w ∈ {a,b}* } (Example 3.3.1)", WcwReverse),
        Pattern("tm-starts-aaa", "Starts with aaa", PatternRelation.StartsWith, "aaa", false),
        Pattern("tm-ends-aaa", "Ends with aaa", PatternRelation.EndsWith, "aaa", false),
        Pattern("tm-contains-aaa", "Contains aaa", PatternRelation.Contains, "aaa", false),
        Pattern("tm-not-contains-bbba", "Does not contain bbba", PatternRelation.Contains, "bbba", true),
        new("tm-length-mod-4", "|w| divisible by 4", "L = { w ∈ {a,b}* | |w| is divisible by 4 }", LengthDivisibleByFour)
    ];

    public static SampleMachine? Find(string id) => All.FirstOrDefault(s => s.Id == id);

    public static IEnumerable<SampleMachine> For(MachineKind kind) => All.Where(s => s.Kind == kind);

    private static Automaton Make(MachineKind kind, string name, string description, string sigma,
        (string Name, double X, double Y)[] states, string initial, string[] final)
    {
        var m = new Automaton { Kind = kind, Name = name, Description = description, Alphabet = sigma.ToList() };
        foreach (var (stateName, x, y) in states)
        {
            m.States.Add(new StateNode { Name = stateName, X = x, Y = y, IsInitial = stateName == initial, IsFinal = final.Contains(stateName) });
        }
        return m;
    }

    private static void Rule(Automaton m, string from, string read, string to) =>
        m.Transitions.Add(new TransitionRule { From = from, Read = read, To = to });

    private static void Pda(Automaton m, string from, string read, string pop, string to, string push) =>
        m.Transitions.Add(new TransitionRule { From = from, Read = read, Pop = pop, To = to, Push = push });

    private static void Tm(Automaton m, string from, char read, string to, string action) =>
        m.Transitions.Add(new TransitionRule { From = from, Read = read.ToString(), To = to, Action = action });

    private static Automaton StartsWithAEndsWithBb()
    {
        var m = Make(MachineKind.Dfa, "Starts with a, ends with bb", "Regular expression a(a + b)*bb.", "ab",
            [("q0", 120, 250), ("q1", 300, 250), ("q2", 480, 250), ("q3", 660, 250), ("q4", 120, 430)], "q0", ["q3"]);
        Rule(m, "q0", "a", "q1"); Rule(m, "q0", "b", "q4");
        Rule(m, "q1", "a", "q1"); Rule(m, "q1", "b", "q2");
        Rule(m, "q2", "a", "q1"); Rule(m, "q2", "b", "q3");
        Rule(m, "q3", "a", "q1"); Rule(m, "q3", "b", "q3");
        Rule(m, "q4", "a", "q4"); Rule(m, "q4", "b", "q4");
        return m;
    }

    private static Automaton BsDivisibleByThree()
    {
        var m = Make(MachineKind.Dfa, "Number of b's divisible by 3", "Each state remembers the count of b's mod 3.", "ab",
            [("q0", 160, 260), ("q1", 420, 260), ("q2", 680, 260)], "q0", ["q0"]);
        Rule(m, "q0", "a", "q0"); Rule(m, "q0", "b", "q1");
        Rule(m, "q1", "a", "q1"); Rule(m, "q1", "b", "q2");
        Rule(m, "q2", "a", "q2"); Rule(m, "q2", "b", "q0");
        return m;
    }

    private static Automaton NoAba()
    {
        var m = Make(MachineKind.Dfa, "Does not contain aba", "States track the longest suffix that is a prefix of aba.", "ab",
            [("q0", 140, 260), ("q1", 340, 260), ("q2", 540, 260), ("q3", 740, 260)], "q0", ["q0", "q1", "q2"]);
        Rule(m, "q0", "a", "q1"); Rule(m, "q0", "b", "q0");
        Rule(m, "q1", "a", "q1"); Rule(m, "q1", "b", "q2");
        Rule(m, "q2", "a", "q3"); Rule(m, "q2", "b", "q0");
        Rule(m, "q3", "a", "q3"); Rule(m, "q3", "b", "q3");
        return m;
    }

    private static Automaton ContainsBba()
    {
        var m = Make(MachineKind.Nfa, "Contains bba", "Labels may be whole strings: Δ ⊆ K × Σ* × K.", "ab",
            [("q0", 200, 280), ("q1", 600, 280)], "q0", ["q1"]);
        Rule(m, "q0", "a", "q0"); Rule(m, "q0", "b", "q0");
        Rule(m, "q0", "bba", "q1");
        Rule(m, "q1", "a", "q1"); Rule(m, "q1", "b", "q1");
        return m;
    }

    private static Automaton StartsBabOrEndsAba()
    {
        var m = Make(MachineKind.Nfa, "Starts with bab or ends with aba", "An e-move guesses which half of the union to check.", "ab",
            [("s", 110, 270), ("p0", 300, 160), ("p1", 560, 160), ("r0", 300, 400), ("r1", 560, 400)], "s", ["p1", "r1"]);
        Rule(m, "s", "", "p0"); Rule(m, "s", "", "r0");
        Rule(m, "p0", "bab", "p1");
        Rule(m, "p1", "a", "p1"); Rule(m, "p1", "b", "p1");
        Rule(m, "r0", "a", "r0"); Rule(m, "r0", "b", "r0");
        Rule(m, "r0", "aba", "r1");
        return m;
    }

    private static Automaton AnBn()
    {
        var m = Make(MachineKind.Pda, "aⁿbⁿ", "Push an a for every a, pop one for every b.", "ab",
            [("s", 260, 280), ("f", 620, 280)], "s", ["s", "f"]);
        m.StackAlphabet = ['a'];
        Pda(m, "s", "a", "", "s", "a");
        Pda(m, "s", "b", "a", "f", "");
        Pda(m, "f", "b", "a", "f", "");
        return m;
    }

    private static Automaton WcwReverse()
    {
        var m = Make(MachineKind.Pda, "wcwᴿ", "Copy w onto the stack, switch on c, then match wᴿ against the stack.", "abc",
            [("s", 260, 280), ("f", 620, 280)], "s", ["f"]);
        m.StackAlphabet = ['a', 'b'];
        Pda(m, "s", "a", "", "s", "a");
        Pda(m, "s", "b", "", "s", "b");
        Pda(m, "s", "c", "", "f", "");
        Pda(m, "f", "a", "a", "f", "");
        Pda(m, "f", "b", "b", "f", "");
        return m;
    }

    private static SampleMachine Pattern(string id, string title, PatternRelation relation, string pattern, bool negated)
    {
        var language = new PatternLanguage(relation, pattern, negated);
        return new SampleMachine(id, title, language.SetNotation, () =>
        {
            var m = PatternMachines.TuringMachine(language);
            m.Name = title;
            return m;
        });
    }

    /// <summary>The example from the notes: count symbols in blocks of four, accepting on # at the end of a block.</summary>
    private static Automaton LengthDivisibleByFour()
    {
        var m = new Automaton
        {
            Kind = MachineKind.Turing,
            IsMachineSchema = true,
            Name = "|w| divisible by 4",
            Description = "Move right in blocks of four; reaching # at the end of a block means |w| ≡ 0 (mod 4).",
            Alphabet = ['a', 'b'],
            States =
            [
                new StateNode { Name = "m0", Machine = "L# R", X = 110, Y = 230, IsInitial = true },
                new StateNode { Name = "m1", Machine = "R", X = 280, Y = 230 },
                new StateNode { Name = "m2", Machine = "R", X = 450, Y = 230 },
                new StateNode { Name = "m3", Machine = "R", X = 620, Y = 230 },
                new StateNode { Name = "m4", Machine = "R", X = 790, Y = 230 },
                new StateNode { Name = "acc", Machine = "E Y R", X = 450, Y = 70 },
                new StateNode { Name = "rej", Machine = "E N R", X = 450, Y = 400 }
            ]
        };
        void Arrow(string from, string read, string to) => m.Transitions.Add(new TransitionRule { From = from, Read = read, To = to });
        Arrow("m0", "a,b", "m1");
        Arrow("m1", "a,b", "m2");
        Arrow("m2", "a,b", "m3");
        Arrow("m3", "a,b", "m4");
        Arrow("m4", "a,b", "m1");
        Arrow("m0", "#", "acc");
        Arrow("m4", "#", "acc");
        foreach (var node in new[] { "m1", "m2", "m3" }) Arrow(node, "#", "rej");
        return m;
    }
}
