using ProfAlan.Domain.Automata;

namespace ProfAlan.Domain.Regular;

/// <summary>
/// A complete DFA as a table, the working form for the textbook constructions: subset
/// construction, products for ∩ and +, complement and minimization. Convert it to an
/// <see cref="Automaton"/> to draw or run it.
/// </summary>
public sealed class Dfa
{
    public Dfa(string alphabet, int[,] delta, int start, IEnumerable<int> accepting)
    {
        Alphabet = alphabet;
        Delta = delta;
        Start = start;
        Accepting = accepting.ToHashSet();
    }

    public string Alphabet { get; }
    public int[,] Delta { get; }
    public int Start { get; }
    public IReadOnlySet<int> Accepting { get; }
    public int StateCount => Delta.GetLength(0);

    public int Next(int state, char symbol) => Delta[state, Alphabet.IndexOf(symbol)];

    public bool Accepts(string w)
    {
        var q = Start;
        foreach (var c in w)
        {
            var i = Alphabet.IndexOf(c);
            if (i < 0) return false;
            q = Delta[q, i];
        }
        return Accepting.Contains(q);
    }

    /// <summary>Builds the DFA whose states are the values reachable from <paramref name="start"/> under <paramref name="step"/>.</summary>
    public static Dfa FromFunction<T>(string alphabet, T start, Func<T, char, T> step, Func<T, bool> accept) where T : notnull =>
        Explore(alphabet, start, step, accept).Dfa;

    private static (Dfa Dfa, List<T> States) Explore<T>(string alphabet, T start, Func<T, char, T> step, Func<T, bool> accept) where T : notnull
    {
        var index = new Dictionary<T, int> { [start] = 0 };
        var order = new List<T> { start };
        var rows = new List<int[]>();
        for (var i = 0; i < order.Count; i++)
        {
            var row = new int[alphabet.Length];
            for (var a = 0; a < alphabet.Length; a++)
            {
                var next = step(order[i], alphabet[a]);
                if (!index.TryGetValue(next, out var j))
                {
                    j = order.Count;
                    index[next] = j;
                    order.Add(next);
                    if (order.Count > 4000) throw new InvalidOperationException("The language needs too many states to draw.");
                }
                row[a] = j;
            }
            rows.Add(row);
        }
        var dfa = new Dfa(alphabet, ToTable(rows, alphabet.Length), 0, order.Select((s, i) => (s, i)).Where(p => accept(p.s)).Select(p => p.i));
        return (dfa, order);
    }

    /// <summary>The subset construction (with e-closures), keeping the set of NFA states behind each DFA state.</summary>
    public static (Dfa Dfa, IReadOnlyList<SortedSet<int>> Subsets) Determinize(EpsilonNfa nfa, string alphabet)
    {
        var (dfa, keys) = Explore(alphabet, Key(nfa.InitialSet()), (key, c) => Key(nfa.Step(Parse(key), c)), key => nfa.IsAccepting(Parse(key)));
        return (dfa, keys.Select(Parse).ToList());

        static string Key(SortedSet<int> set) => string.Join(",", set);
        static SortedSet<int> Parse(string key) => new(key.Length == 0 ? [] : key.Split(',').Select(int.Parse));
    }

    public static Dfa FromRegex(string regex, string alphabet) =>
        Determinize(EpsilonNfa.FromRegex(RegexParser.Parse(regex)), alphabet).Dfa.Minimize();

    public static Dfa FromAutomaton(Automaton machine) =>
        Determinize(EpsilonNfa.FromAutomaton(machine), new string(machine.Alphabet.Distinct().OrderBy(c => c).ToArray())).Dfa;

    public Dfa Complement() => new(Alphabet, Delta, Start, Enumerable.Range(0, StateCount).Where(q => !Accepting.Contains(q)));

    public Dfa Intersect(Dfa other) => Product(other, (x, y) => x && y);

    public Dfa Union(Dfa other) => Product(other, (x, y) => x || y);

    public Dfa Product(Dfa other, Func<bool, bool, bool> accept) =>
        FromFunction(Alphabet, (Start, other.Start), (p, c) => (Next(p.Item1, c), other.Next(p.Item2, c)),
            p => accept(Accepting.Contains(p.Item1), other.Accepting.Contains(p.Item2)));

    /// <summary>L(this)L(other): join the two machines with e-moves, then determinize.</summary>
    public Dfa Concat(Dfa other) => FromNfa(Construction.Concat(ToAutomaton(), other.ToAutomaton()));

    public Dfa Star() => FromNfa(Construction.Star(ToAutomaton()));

    private Dfa FromNfa(Automaton nfa) => Determinize(EpsilonNfa.FromAutomaton(nfa), Alphabet).Dfa.Minimize();

    /// <summary>Moore's algorithm: merge states that no string can tell apart, after dropping unreachable ones.</summary>
    public Dfa Minimize()
    {
        var reachable = new List<int> { Start };
        var seen = new HashSet<int> { Start };
        for (var i = 0; i < reachable.Count; i++)
        {
            for (var a = 0; a < Alphabet.Length; a++)
            {
                if (seen.Add(Delta[reachable[i], a])) reachable.Add(Delta[reachable[i], a]);
            }
        }

        var block = reachable.ToDictionary(q => q, q => Accepting.Contains(q) ? 1 : 0);
        while (true)
        {
            var signatures = reachable.ToDictionary(q => q,
                q => block[q] + ":" + string.Join(",", Enumerable.Range(0, Alphabet.Length).Select(a => block[Delta[q, a]])));
            var ids = new Dictionary<string, int>();
            // Number the blocks in breadth-first order so the start state is always q0.
            foreach (var q in reachable)
            {
                if (!ids.ContainsKey(signatures[q])) ids[signatures[q]] = ids.Count;
            }
            var next = reachable.ToDictionary(q => q, q => ids[signatures[q]]);
            var stable = ids.Count == block.Values.Distinct().Count();
            block = next;
            if (stable) break;
        }

        var count = block.Values.Distinct().Count();
        var table = new int[count, Alphabet.Length];
        foreach (var q in reachable)
        {
            for (var a = 0; a < Alphabet.Length; a++) table[block[q], a] = block[Delta[q, a]];
        }
        return new Dfa(Alphabet, table, block[Start], reachable.Where(Accepting.Contains).Select(q => block[q]).Distinct());
    }

    /// <summary>States from which no accepting state can be reached: the dead states.</summary>
    public IReadOnlySet<int> DeadStates()
    {
        var alive = Accepting.ToHashSet();
        var changed = true;
        while (changed)
        {
            changed = false;
            for (var q = 0; q < StateCount; q++)
            {
                if (alive.Contains(q)) continue;
                if (Enumerable.Range(0, Alphabet.Length).Any(a => alive.Contains(Delta[q, a])))
                {
                    alive.Add(q);
                    changed = true;
                }
            }
        }
        return Enumerable.Range(0, StateCount).Where(q => !alive.Contains(q)).ToHashSet();
    }

    /// <summary>
    /// Draws the DFA: states q0, q1, … in breadth-first order and a dead state named d. Labels can
    /// be replaced, for example with the subsets from the subset construction.
    /// </summary>
    public Automaton ToAutomaton(MachineKind kind = MachineKind.Dfa, string name = "DFA", IReadOnlyList<string>? labels = null)
    {
        var dead = DeadStates();
        var names = new string[StateCount];
        var n = 0;
        for (var q = 0; q < StateCount; q++)
        {
            names[q] = labels?[q] ?? (dead.Contains(q) && q != Start ? (dead.Count == 1 ? "d" : $"d{q}") : $"q{n++}");
        }

        var machine = new Automaton
        {
            Kind = kind,
            Name = name,
            Alphabet = Alphabet.ToList(),
            States = Enumerable.Range(0, StateCount)
                .Select(q => new StateNode { Name = names[q], IsInitial = q == Start, IsFinal = Accepting.Contains(q) })
                .ToList()
        };
        for (var q = 0; q < StateCount; q++)
        {
            foreach (var group in Enumerable.Range(0, Alphabet.Length).GroupBy(a => Delta[q, a]))
            {
                foreach (var a in group)
                {
                    machine.Transitions.Add(new TransitionRule { From = names[q], To = names[group.Key], Read = Alphabet[a].ToString() });
                }
            }
        }
        machine.ArrangeLeftToRight();
        return machine;
    }

    private static int[,] ToTable(List<int[]> rows, int width)
    {
        var table = new int[rows.Count, width];
        for (var i = 0; i < rows.Count; i++)
        {
            for (var a = 0; a < width; a++) table[i, a] = rows[i][a];
        }
        return table;
    }
}
