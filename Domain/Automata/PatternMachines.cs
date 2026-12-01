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
                for (var i = 0; i < k; i++) Node($"m{i}", "R", 110 + (i + 1) * Gap, Row);
                Node("acc", $"R# E {yes} R", 110 + (k + 1) * Gap, Row);
                Node("rej", reject, 110 + (k + 1) * Gap / 2, Row + 170);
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
