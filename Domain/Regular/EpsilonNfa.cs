using ProfAlan.Domain.Automata;

namespace ProfAlan.Domain.Regular;

public sealed class EpsilonNfa
{
    private readonly List<List<(char? Symbol, int To)>> edges = [];
    private readonly HashSet<int> accepting = [];

    public int Start { get; private set; }
    public int StateCount => edges.Count;

    private int NewState()
    {
        edges.Add([]);
        return edges.Count - 1;
    }

    private void Connect(int from, char? symbol, int to) => edges[from].Add((symbol, to));

    public static EpsilonNfa FromRegex(RegexNode regex)
    {
        var nfa = new EpsilonNfa();
        var (start, end) = nfa.Build(regex);
        nfa.Start = start;
        nfa.accepting.Add(end);
        return nfa;
    }

    private (int Start, int End) Build(RegexNode node)
    {
        int s, f;
        switch (node)
        {
            case RegexNode.EmptySet:
                return (NewState(), NewState());
            case RegexNode.EmptyString:
                s = NewState();
                f = NewState();
                Connect(s, null, f);
                return (s, f);
            case RegexNode.Symbol sym:
                s = NewState();
                f = NewState();
                Connect(s, sym.Value, f);
                return (s, f);
            case RegexNode.Concat c:
                var left = Build(c.Left);
                var right = Build(c.Right);
                Connect(left.End, null, right.Start);
                return (left.Start, right.End);
            case RegexNode.Union u:
                s = NewState();
                var a = Build(u.Left);
                var b = Build(u.Right);
                f = NewState();
                Connect(s, null, a.Start);
                Connect(s, null, b.Start);
                Connect(a.End, null, f);
                Connect(b.End, null, f);
                return (s, f);
            case RegexNode.Star st:
                s = NewState();
                var inner = Build(st.Inner);
                f = NewState();
                Connect(s, null, inner.Start);
                Connect(s, null, f);
                Connect(inner.End, null, inner.Start);
                Connect(inner.End, null, f);
                return (s, f);
            default:
                throw new NotSupportedException(node.GetType().Name);
        }
    }

    public static EpsilonNfa FromAutomaton(Automaton machine)
    {
        if (machine.Kind is not (MachineKind.Dfa or MachineKind.Nfa))
        {
            throw new ArgumentException("Only finite automata describe regular languages directly.", nameof(machine));
        }

        var nfa = new EpsilonNfa();
        var index = machine.States.ToDictionary(s => s.Name, _ => nfa.NewState());
        nfa.Start = machine.InitialState is { } s ? index[s.Name] : nfa.NewState();
        foreach (var f in machine.States.Where(q => q.IsFinal)) nfa.accepting.Add(index[f.Name]);

        foreach (var rule in machine.Transitions)
        {
            if (!index.TryGetValue(rule.From, out var from) || !index.TryGetValue(rule.To, out var to)) continue;
            if (rule.Read.Length == 0)
            {
                nfa.Connect(from, null, to);
                continue;
            }

            var current = from;
            for (var i = 0; i < rule.Read.Length; i++)
            {
                var next = i == rule.Read.Length - 1 ? to : nfa.NewState();
                nfa.Connect(current, rule.Read[i], next);
                current = next;
            }
        }
        return nfa;
    }

    public Automaton ToAutomaton(IEnumerable<char> alphabet)
    {
        var reachable = new List<int> { Start };
        var seen = new HashSet<int> { Start };
        for (var i = 0; i < reachable.Count; i++)
        {
            foreach (var (_, to) in edges[reachable[i]])
            {
                if (seen.Add(to)) reachable.Add(to);
            }
        }

        var names = reachable.Select((q, i) => (q, i)).ToDictionary(p => p.q, p => $"q{p.i}");
        var machine = new Automaton
        {
            Kind = MachineKind.Nfa,
            Name = "NFA from regular expression",
            Alphabet = alphabet.Distinct().OrderBy(c => c).ToList(),
            States = reachable.Select(q => new StateNode { Name = names[q], IsInitial = q == Start, IsFinal = accepting.Contains(q) }).ToList()
        };
        foreach (var q in reachable)
        {
            foreach (var (symbol, to) in edges[q])
            {
                machine.Transitions.Add(new TransitionRule { From = names[q], To = names[to], Read = symbol?.ToString() ?? "" });
            }
        }
        machine.ArrangeLeftToRight();
        return machine;
    }

    // Same language with no e-arrows: states with identical futures are merged and chains become string arrows.
    public Automaton ToStringNfa(IEnumerable<char> alphabet)
    {
        var kept = new List<int> { Start };
        foreach (var list in edges)
        {
            foreach (var (symbol, to) in list)
            {
                if (symbol is not null && !kept.Contains(to)) kept.Add(to);
            }
        }
        var index = kept.Select((q, i) => (q, i)).ToDictionary(p => p.q, p => p.i);
        var final = new HashSet<int>();
        var arrows = new HashSet<(int From, string Read, int To)>();
        foreach (var p in kept)
        {
            foreach (var q in Closure([p]))
            {
                if (accepting.Contains(q)) final.Add(index[p]);
                foreach (var (symbol, to) in edges[q])
                {
                    if (symbol is { } a) arrows.Add((index[p], a.ToString(), index[to]));
                }
            }
        }

        var live = new HashSet<int>(final) { 0 };
        for (var grew = true; grew;)
        {
            grew = false;
            foreach (var e in arrows) grew |= live.Contains(e.To) && live.Add(e.From);
        }
        arrows.RemoveWhere(e => !live.Contains(e.From) || !live.Contains(e.To));

        var block = Enumerable.Range(0, kept.Count).ToDictionary(q => q, q => final.Contains(q) ? 1 : 0);
        for (var count = block.Values.Distinct().Count(); ;)
        {
            var signature = block.Keys.ToDictionary(q => q, q => block[q] + "|" + string.Join(",", arrows.Where(e => e.From == q).Select(e => $"{e.Read}{block[e.To]}").Distinct().Order()));
            var ids = signature.Values.Distinct().Select((s, i) => (s, i)).ToDictionary(p => p.s, p => p.i);
            block = signature.ToDictionary(p => p.Key, p => ids[p.Value]);
            if (ids.Count == count) break;
            count = ids.Count;
        }

        var start = block[0];
        var finals = final.Select(q => block[q]).ToHashSet();
        var merged = arrows.Select(e => (block[e.From], e.Read, block[e.To])).Distinct().ToList();
        for (var changed = true; changed;)
        {
            changed = false;
            foreach (var q in merged.Select(e => e.Item1).Concat(merged.Select(e => e.Item3)).Distinct().ToList())
            {
                if (q == start || finals.Contains(q)) continue;
                var into = merged.Where(e => e.Item3 == q).ToList();
                var outOf = merged.Where(e => e.Item1 == q).ToList();
                if (into.Count == 0 || outOf.Count != 1 || into.Any(e => e.Item1 == q) || outOf[0].Item3 == q) continue;
                merged.Remove(outOf[0]);
                foreach (var e in into)
                {
                    merged.Remove(e);
                    merged.Add((e.Item1, e.Read + outOf[0].Read, outOf[0].Item3));
                }
                merged = merged.Distinct().ToList();
                changed = true;
                break;
            }
        }

        var order = new List<int> { start };
        for (var i = 0; i < order.Count; i++)
        {
            foreach (var e in merged.Where(e => e.Item1 == order[i]).OrderBy(e => e.Read))
            {
                if (!order.Contains(e.Item3)) order.Add(e.Item3);
            }
        }
        var names = order.Select((q, i) => (q, i)).ToDictionary(p => p.q, p => $"q{p.i}");
        var machine = new Automaton
        {
            Kind = MachineKind.Nfa,
            Name = "NFA from regular expression",
            Alphabet = alphabet.Distinct().OrderBy(c => c).ToList(),
            States = order.Select(q => new StateNode { Name = names[q], IsInitial = q == start, IsFinal = finals.Contains(q) }).ToList()
        };
        foreach (var (from, read, to) in merged.Where(e => names.ContainsKey(e.Item1)))
        {
            machine.Transitions.Add(new TransitionRule { From = names[from], To = names[to], Read = read });
        }
        machine.ArrangeLeftToRight();
        return machine;
    }

    public SortedSet<int> Closure(IEnumerable<int> states)
    {
        var closure = new SortedSet<int>(states);
        var stack = new Stack<int>(closure);
        while (stack.Count > 0)
        {
            foreach (var (symbol, to) in edges[stack.Pop()])
            {
                if (symbol is null && closure.Add(to)) stack.Push(to);
            }
        }
        return closure;
    }

    public SortedSet<int> Step(IEnumerable<int> states, char symbol) =>
        Closure(states.SelectMany(q => edges[q].Where(e => e.Symbol == symbol).Select(e => e.To)));

    public bool IsAccepting(IEnumerable<int> states) => states.Any(accepting.Contains);

    public SortedSet<int> InitialSet() => Closure([Start]);

    public bool Accepts(string input)
    {
        var current = InitialSet();
        foreach (var c in input)
        {
            current = Step(current, c);
            if (current.Count == 0) return false;
        }
        return IsAccepting(current);
    }

    public IReadOnlyList<string> SampleMembers(IReadOnlyCollection<char> alphabet, int count, int maxLength = 8)
    {
        var found = new List<string>();
        var frontier = new List<(string Word, SortedSet<int> States)> { ("", InitialSet()) };
        var ordered = alphabet.Distinct().OrderBy(c => c).ToList();

        for (var length = 0; length <= maxLength && found.Count < count && frontier.Count > 0; length++)
        {
            foreach (var (word, states) in frontier)
            {
                if (IsAccepting(states)) found.Add(word);
                if (found.Count >= count) break;
            }

            var next = new List<(string, SortedSet<int>)>();
            foreach (var (word, states) in frontier)
            {
                foreach (var c in ordered)
                {
                    var moved = Step(states, c);
                    if (moved.Count > 0) next.Add((word + c, moved));
                }
                if (next.Count > 4000) break;
            }
            frontier = next;
        }
        return found;
    }
}
