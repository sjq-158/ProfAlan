using ProfAlan.Domain.Automata;
using ProfAlan.Domain.Regular;

namespace ProfAlan.Domain.Languages;

/// <summary>
/// A nondeterministic machine for a language rule, drawn the way it is on paper: "starts with aa"
/// is one arrow reading aa into a state that loops on Σ, "ends with bb" loops first and reads bb last.
/// Conditions in a group are intersected without determinizing, and a run of states with one way in
/// and one way out becomes a single arrow that reads the whole string.
/// </summary>
public static class RuleNfa
{
    private sealed record Edge(int From, string Read, int To);

    private sealed class Machine
    {
        public int Count;
        public int Start;
        public readonly HashSet<int> Finals = [];
        public readonly List<Edge> Edges = [];

        public int Add() => Count++;
    }

    private const int MaxStates = 60;

    public static Automaton Build(LanguageRule rule)
    {
        var alphabet = rule.Alphabet;
        Automaton Group(ConditionGroup g) => ToAutomaton(Compress(Trim(g.Conditions.Select(c => ForCondition(c, alphabet)).Aggregate(Intersect))), alphabet);
        var nfa = rule.Terms().Select(term => term.Select(Group).Aggregate(Construction.Concat)).Aggregate(Construction.Union);
        nfa.Kind = MachineKind.Nfa;
        nfa.ArrangeLeftToRight();
        return nfa;
    }

    private static Machine ForCondition(Condition c, string alphabet) => c.Kind switch
    {
        ConditionKind.StartsWith => Chains(c.Targets, alphabet, loopStart: false, loopEnd: true),
        ConditionKind.EndsWith => Chains(c.Targets, alphabet, loopStart: true, loopEnd: false),
        ConditionKind.Contains => Chains(c.Targets, alphabet, loopStart: true, loopEnd: true),
        _ => FromDfa(RuleCompiler.Compile(c, alphabet).Minimize())
    };

    /// <summary>A start, one chain of states per target, and a shared final state, with Σ-loops where the condition allows them.</summary>
    private static Machine Chains(IEnumerable<string> targets, string alphabet, bool loopStart, bool loopEnd)
    {
        var m = new Machine();
        m.Start = m.Add();
        var final = m.Add();
        m.Finals.Add(final);
        foreach (var target in targets)
        {
            var at = m.Start;
            for (var i = 0; i < target.Length; i++)
            {
                var next = i == target.Length - 1 ? final : m.Add();
                m.Edges.Add(new Edge(at, target[i].ToString(), next));
                at = next;
            }
        }
        foreach (var a in alphabet)
        {
            if (loopStart) m.Edges.Add(new Edge(m.Start, a.ToString(), m.Start));
            if (loopEnd) m.Edges.Add(new Edge(final, a.ToString(), final));
        }
        return m;
    }

    /// <summary>The DFA with its dead state left out: a partial DFA is already an NFA.</summary>
    private static Machine FromDfa(Dfa dfa)
    {
        var dead = dfa.DeadStates();
        var index = new Dictionary<int, int>();
        var m = new Machine();
        foreach (var q in Enumerable.Range(0, dfa.StateCount).Where(q => !dead.Contains(q) || q == dfa.Start)) index[q] = m.Add();
        m.Start = index[dfa.Start];
        foreach (var q in dfa.Accepting) if (index.TryGetValue(q, out var i)) m.Finals.Add(i);
        foreach (var (q, i) in index)
        {
            foreach (var a in dfa.Alphabet)
            {
                if (index.TryGetValue(dfa.Next(q, a), out var j)) m.Edges.Add(new Edge(i, a.ToString(), j));
            }
        }
        return m;
    }

    /// <summary>The product of two single-symbol NFAs, reachable pairs only.</summary>
    private static Machine Intersect(Machine x, Machine y)
    {
        var m = new Machine();
        var index = new Dictionary<(int, int), int>();
        var queue = new Queue<(int, int)>();
        int Pair((int, int) p)
        {
            if (index.TryGetValue(p, out var i)) return i;
            if (m.Count >= MaxStates) throw new InvalidOperationException("The NFA for this definition is too large to draw.");
            index[p] = i = m.Add();
            if (x.Finals.Contains(p.Item1) && y.Finals.Contains(p.Item2)) m.Finals.Add(i);
            queue.Enqueue(p);
            return i;
        }
        m.Start = Pair((x.Start, y.Start));
        while (queue.Count > 0)
        {
            var (p, q) = queue.Dequeue();
            var from = index[(p, q)];
            foreach (var e in x.Edges.Where(e => e.From == p))
            {
                foreach (var f in y.Edges.Where(f => f.From == q && f.Read == e.Read))
                {
                    m.Edges.Add(new Edge(from, e.Read, Pair((e.To, f.To))));
                }
            }
        }
        return m;
    }

    /// <summary>Drops states that cannot reach a final state, and their arrows.</summary>
    private static Machine Trim(Machine m)
    {
        var live = new HashSet<int>(m.Finals);
        bool grew;
        do
        {
            grew = false;
            foreach (var e in m.Edges) grew |= live.Contains(e.To) && live.Add(e.From);
        } while (grew);
        m.Edges.RemoveAll(e => !live.Contains(e.From) || !live.Contains(e.To));
        return m;
    }

    /// <summary>Joins p -u-> q -v-> r into p -uv-> r while q has exactly one arrow in and one out.</summary>
    private static Machine Compress(Machine m)
    {
        var removed = new HashSet<int>();
        bool changed;
        do
        {
            changed = false;
            for (var q = 0; q < m.Count; q++)
            {
                if (q == m.Start || m.Finals.Contains(q) || removed.Contains(q)) continue;
                var into = m.Edges.Where(e => e.To == q).ToList();
                var outOf = m.Edges.Where(e => e.From == q).ToList();
                if (into.Count != 1 || outOf.Count != 1 || into[0].From == q || outOf[0].To == q) continue;
                m.Edges.Remove(into[0]);
                m.Edges.Remove(outOf[0]);
                m.Edges.Add(new Edge(into[0].From, into[0].Read + outOf[0].Read, outOf[0].To));
                removed.Add(q);
                changed = true;
            }
        } while (changed);
        return m;
    }

    private static Automaton ToAutomaton(Machine m, string alphabet)
    {
        var order = new List<int> { m.Start };
        for (var i = 0; i < order.Count; i++)
        {
            foreach (var e in m.Edges.Where(e => e.From == order[i]).OrderBy(e => e.Read))
            {
                if (!order.Contains(e.To)) order.Add(e.To);
            }
        }
        var names = order.Select((q, i) => (q, i)).ToDictionary(p => p.q, p => $"q{p.i}");
        var a = new Automaton { Kind = MachineKind.Nfa, Alphabet = alphabet.ToList() };
        foreach (var q in order) a.States.Add(new StateNode { Name = names[q], IsInitial = q == m.Start, IsFinal = m.Finals.Contains(q) });
        foreach (var e in m.Edges.Where(e => names.ContainsKey(e.From)).Distinct())
        {
            a.Transitions.Add(new TransitionRule { From = names[e.From], To = names[e.To], Read = e.Read });
        }
        a.ArrangeLeftToRight();
        return a;
    }
}
