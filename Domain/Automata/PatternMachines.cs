using ProfAlan.Domain.Regular;

namespace ProfAlan.Domain.Automata;

public enum PatternRelation
{
    StartsWith,
    EndsWith,
    Contains
}

/// <summary>A language like "w starts with aab" or "w does not contain bb" over an alphabet.</summary>
public sealed record PatternLanguage(PatternRelation Relation, string Pattern, bool Negated, string Alphabet = "ab")
{
    public string Describe()
    {
        var verb = (Relation, Negated) switch
        {
            (PatternRelation.StartsWith, false) => "starts with",
            (PatternRelation.StartsWith, true) => "does not start with",
            (PatternRelation.EndsWith, false) => "ends with",
            (PatternRelation.EndsWith, true) => "does not end with",
            (PatternRelation.Contains, false) => "contains",
            _ => "does not contain"
        };
        return $"w {verb} {Pattern}";
    }

    public string SetNotation => $"L = {{ w ∈ {{{string.Join(",", Alphabet.ToCharArray())}}}* | {Describe()} }}";

    /// <summary>The definition itself, used to check the generated machines.</summary>
    public bool Contains(string w)
    {
        var holds = Relation switch
        {
            PatternRelation.StartsWith => w.StartsWith(Pattern, StringComparison.Ordinal),
            PatternRelation.EndsWith => w.EndsWith(Pattern, StringComparison.Ordinal),
            _ => w.Contains(Pattern, StringComparison.Ordinal)
        };
        return holds != Negated;
    }
}

/// <summary>
/// Builds the classic pattern machines two ways: as a DFA in dot notation, and as a Turing
/// machine schema in the notation from class (L#, R, R#, E, Y/N), laid out left to right.
/// </summary>
public static class PatternMachines
{
    private const double Gap = 170;
    private const double Row = 230;

    public static Automaton Dfa(PatternLanguage language)
    {
        Require(language);
        var p = language.Pattern;
        var k = p.Length;
        var sigma = language.Alphabet;
        var m = new Automaton
        {
            Kind = MachineKind.Dfa,
            Name = $"DFA: {language.Describe()}",
            Description = language.SetNotation,
            Alphabet = sigma.ToList()
        };

        for (var i = 0; i <= k; i++)
        {
            m.States.Add(new StateNode { Name = $"q{i}", X = 110 + i * Gap, Y = Row, IsInitial = i == 0 });
        }

        bool[] accepting;
        if (language.Relation == PatternRelation.StartsWith)
        {
            m.States.Add(new StateNode { Name = "d", X = 110 + Gap, Y = Row + 170 });
            for (var i = 0; i < k; i++)
            {
                foreach (var c in sigma) Add(m, $"q{i}", c, c == p[i] ? $"q{i + 1}" : "d");
            }
            foreach (var c in sigma)
            {
                Add(m, $"q{k}", c, $"q{k}");
                Add(m, "d", c, "d");
            }
            accepting = [.. Enumerable.Range(0, k + 1).Select(i => i == k), false];
        }
        else
        {
            for (var i = 0; i <= k; i++)
            {
                foreach (var c in sigma)
                {
                    var target = language.Relation == PatternRelation.Contains && i == k ? k : Next(p, i, c);
                    Add(m, $"q{i}", c, $"q{target}");
                }
            }
            accepting = Enumerable.Range(0, k + 1).Select(i => i == k).ToArray();
        }

        for (var i = 0; i < m.States.Count; i++) m.States[i].IsFinal = accepting[i] != language.Negated;
        return m;
    }

    public static Automaton TuringMachine(PatternLanguage language)
    {
        Require(language);
        var p = language.Pattern;
        var k = p.Length;
        var sigma = language.Alphabet;
        var yes = language.Negated ? "N" : "Y";
        var no = language.Negated ? "Y" : "N";

        var m = new Automaton
        {
            Kind = MachineKind.Turing,
            IsMachineSchema = true,
            Name = $"TM: {language.Describe()}",
            Description = $"{language.SetNotation}. The tape starts as #w# and the machine leaves Y or N.",
            Alphabet = sigma.ToList()
        };

        StateNode Node(string name, string machine, double x, double y, bool initial = false)
        {
            var node = new StateNode { Name = name, Machine = machine, X = x, Y = y, IsInitial = initial };
            m.States.Add(node);
            return node;
        }

        var reject = $"E {no} R";
        switch (language.Relation)
        {
            case PatternRelation.StartsWith:
            {
                // > L# R --p0--> R --p1--> ... --p(k-1)--> R# E Y R, any mismatch or # to E N R.
                for (var i = 0; i < k; i++) Node($"m{i}", i == 0 ? "L# R" : "R", 110 + i * Gap, Row, i == 0);
                Node("acc", $"R# E {yes} R", 110 + k * Gap, Row);
                Node("rej", reject, 110 + (k - 1) * Gap / 2, Row + 170);
                for (var i = 0; i < k; i++)
                {
                    Arrow(m, $"m{i}", p[i].ToString(), i == k - 1 ? "acc" : $"m{i + 1}");
                    Arrow(m, $"m{i}", Others(sigma, p[i]) + "#", "rej");
                }
                break;
            }
            case PatternRelation.EndsWith:
            {
                // > L --p(k-1)--> L --p(k-2)--> ... --p0--> R# E Y R, read from the right end.
                for (var i = 0; i < k; i++) Node($"m{i}", "L", 110 + i * Gap, Row, i == 0);
                Node("acc", $"R# E {yes} R", 110 + k * Gap, Row);
                Node("rej", reject, 110 + (k - 1) * Gap / 2, Row + 170);
                for (var i = 0; i < k; i++)
                {
                    var symbol = p[k - 1 - i];
                    Arrow(m, $"m{i}", symbol.ToString(), i == k - 1 ? "acc" : $"m{i + 1}");
                    Arrow(m, $"m{i}", Others(sigma, symbol) + "#", "rej");
                }
                break;
            }
            default:
            {
                // > L# then R per symbol; a mismatch falls back as far as the pattern allows, # rejects.
                Node("start", "L#", 110, Row, initial: true);
                // L# sits right beside the first R, so the pair reads "> L# R" as in the notes.
                const double first = 110 + 85;
                for (var i = 0; i < k; i++) Node($"m{i}", "R", first + i * Gap, Row);
                Node("acc", $"R# E {yes} R", first + k * Gap, Row);
                Node("rej", reject, first + (k - 1) * Gap / 2, Row + 170);
                Arrow(m, "start", "", "m0");
                for (var i = 0; i < k; i++)
                {
                    foreach (var group in sigma.GroupBy(c => Next(p, i, c)))
                    {
                        var target = group.Key == k ? "acc" : $"m{group.Key}";
                        Arrow(m, $"m{i}", new string(group.ToArray()), target);
                    }
                    Arrow(m, $"m{i}", "#", "rej");
                }
                break;
            }
        }
        return m;
    }

    /// <summary>
    /// An NFA in the notation from class, with whole-string arrows such as q0 --aba--> q1. A
    /// negation has no simpler NFA than the complemented DFA, which is itself a valid NFA.
    /// </summary>
    public static Automaton Nfa(PatternLanguage language)
    {
        Require(language);
        if (language.Negated)
        {
            var complement = Dfa(language);
            complement.Kind = MachineKind.Nfa;
            complement.Name = $"NFA: {language.Describe()}";
            return complement;
        }

        var p = language.Pattern;
        var m = new Automaton
        {
            Kind = MachineKind.Nfa,
            Name = $"NFA: {language.Describe()}",
            Description = language.SetNotation,
            Alphabet = language.Alphabet.ToList(),
            States =
            [
                new StateNode { Name = "q0", X = 160, Y = Row, IsInitial = true },
                new StateNode { Name = "q1", X = 480, Y = Row, IsFinal = true }
            ]
        };
        if (language.Relation != PatternRelation.StartsWith) foreach (var c in language.Alphabet) Add(m, "q0", c, "q0");
        m.Transitions.Add(new TransitionRule { From = "q0", To = "q1", Read = p });
        if (language.Relation != PatternRelation.EndsWith) foreach (var c in language.Alphabet) Add(m, "q1", c, "q1");
        return m;
    }

    /// <summary>A PDA that never touches its stack: every regular language is context-free.</summary>
    public static Automaton Pda(PatternLanguage language)
    {
        var m = Dfa(language);
        m.Kind = MachineKind.Pda;
        m.Name = $"PDA: {language.Describe()}";
        m.StackAlphabet = [];
        return m;
    }

    /// <summary>A regular expression: the textbook form for the positive patterns, state elimination for negations.</summary>
    public static string Regex(PatternLanguage language)
    {
        Require(language);
        var any = $"({string.Join(" + ", language.Alphabet.ToCharArray())})*";
        if (!language.Negated)
        {
            return language.Relation switch
            {
                PatternRelation.StartsWith => $"{language.Pattern}{any}",
                PatternRelation.EndsWith => $"{any}{language.Pattern}",
                _ => $"{any}{language.Pattern}{any}"
            };
        }
        return StateElimination.FromDfa(Dfa(language)).ToString();
    }

    /// <summary>A context-free grammar: short hand-written rules for positive patterns, one variable per DFA state for negations.</summary>
    public static string Grammar(PatternLanguage language)
    {
        Require(language);
        var p = language.Pattern;
        var symbols = language.Alphabet.ToCharArray();
        string Loop(char v) => string.Join(" | ", symbols.Select(c => $"{c}{v}"));
        if (!language.Negated)
        {
            return language.Relation switch
            {
                PatternRelation.StartsWith => $"S → {p}T\nT → {Loop('T')} | e",
                PatternRelation.EndsWith => $"S → {Loop('S')} | {p}",
                _ => $"S → {Loop('S')} | {p}T\nT → {Loop('T')} | e"
            };
        }

        var dfa = Dfa(language);
        var names = new Dictionary<string, char>();
        var letters = "SABCDFGHJKMPQRUVWXZ".Where(c => c != 'S').GetEnumerator();
        foreach (var state in dfa.States.OrderBy(s => !s.IsInitial))
        {
            if (state.IsInitial) names[state.Name] = 'S';
            else if (letters.MoveNext()) names[state.Name] = letters.Current;
        }

        // A non-final state that only loops on itself derives nothing, so it is left out.
        bool Productive(string state) => CanReachFinal(dfa, state);
        var lines = new List<string>();
        foreach (var state in dfa.States.OrderBy(s => !s.IsInitial).Where(s => Productive(s.Name)))
        {
            var bodies = dfa.Transitions.Where(t => t.From == state.Name && Productive(t.To)).Select(t => $"{t.Read}{names[t.To]}").ToList();
            if (state.IsFinal) bodies.Add("e");
            lines.Add($"{names[state.Name]} → {string.Join(" | ", bodies)}");
        }
        return string.Join("\n", lines);
    }

    private static bool CanReachFinal(Automaton dfa, string from)
    {
        var seen = new HashSet<string> { from };
        var queue = new Queue<string>([from]);
        while (queue.Count > 0)
        {
            var q = queue.Dequeue();
            if (dfa.FindState(q)?.IsFinal == true) return true;
            foreach (var t in dfa.Transitions.Where(t => t.From == q && seen.Add(t.To))) queue.Enqueue(t.To);
        }
        return false;
    }

    /// <summary>The shortest strings in (or out of) the language, in shortlex order.</summary>
    public static IReadOnlyList<string> Examples(PatternLanguage language, bool members, int count = 8)
    {
        var found = new List<string>();
        var layer = new List<string> { "" };
        for (var length = 0; length <= 8 && found.Count < count; length++)
        {
            found.AddRange(layer.Where(w => language.Contains(w) == members).Take(count - found.Count));
            layer = layer.SelectMany(w => language.Alphabet.Select(c => w + c)).ToList();
        }
        return found;
    }

    /// <summary>The KMP step: how much of the pattern has been matched after reading c with j symbols matched.</summary>
    private static int Next(string p, int j, char c)
    {
        var text = p[..j] + c;
        for (var length = Math.Min(p.Length, text.Length); length > 0; length--)
        {
            if (text.EndsWith(p[..length], StringComparison.Ordinal)) return length;
        }
        return 0;
    }

    private static string Others(string sigma, char c) => new(sigma.Where(x => x != c).ToArray());

    private static void Add(Automaton m, string from, char read, string to) =>
        m.Transitions.Add(new TransitionRule { From = from, Read = read.ToString(), To = to });

    /// <summary>Adds an arrow, merging symbols into an existing arrow between the same two nodes.</summary>
    private static void Arrow(Automaton m, string from, string symbols, string to)
    {
        var existing = m.Transitions.FirstOrDefault(t => t.From == from && t.To == to);
        if (existing is not null && symbols.Length > 0 && existing.Read.Length > 0)
        {
            existing.Read = MachineSchema.ArrowLabel(MachineSchema.ArrowSymbols(existing.Read).Concat(symbols));
            return;
        }
        m.Transitions.Add(new TransitionRule { From = from, To = to, Read = MachineSchema.ArrowLabel(symbols) });
    }

    private static void Require(PatternLanguage language)
    {
        if (language.Pattern.Length == 0 || language.Pattern.Any(c => !language.Alphabet.Contains(c)))
        {
            throw new ArgumentException("The pattern must be a non-empty string over the alphabet.", nameof(language));
        }
    }
}
