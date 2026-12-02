using ProfAlan.Domain.Automata;

namespace ProfAlan.Domain.Regular;

/// <summary>
/// Turns a DFA into an equivalent regular expression by eliminating states one at a time
/// (the generalized-NFA construction), simplifying ∅ and e as it goes.
/// </summary>
/// <summary>One state removed during elimination, and the arrows that replace the paths through it.</summary>
public sealed record EliminationStep(string State, IReadOnlyList<string> NewArrows);

public static class StateElimination
{
    private const string Start = "\u0001start";
    private const string Finish = "\u0001finish";

    public static RegexNode FromDfa(Automaton dfa) => FromDfa(dfa, null);

    /// <summary>The same conversion, recording each eliminated state in <paramref name="steps"/>.</summary>
    public static RegexNode FromDfa(Automaton dfa, List<EliminationStep>? steps)
    {
        var live = LiveStates(dfa);
        if (dfa.InitialState is not { } initial || !live.Contains(initial.Name)) return new RegexNode.EmptySet();

        var edges = new Dictionary<(string, string), RegexNode>();
        void Add(string from, string to, RegexNode node) =>
            edges[(from, to)] = edges.TryGetValue((from, to), out var existing) ? Union(existing, node) : node;

        Add(Start, initial.Name, new RegexNode.EmptyString());
        foreach (var rule in dfa.Transitions.Where(t => live.Contains(t.From) && live.Contains(t.To)))
        {
            Add(rule.From, rule.To, rule.Read.Length == 0 ? new RegexNode.EmptyString() : Word(rule.Read));
        }
        foreach (var final in dfa.States.Where(s => s.IsFinal && live.Contains(s.Name)))
        {
            Add(final.Name, Finish, new RegexNode.EmptyString());
        }

        var remaining = live.ToList();
        while (remaining.Count > 0)
        {
            // Removing the state with the fewest connections first keeps the expression short.
            var k = remaining.OrderBy(s => edges.Keys.Count(e => e.Item2 == s) * edges.Keys.Count(e => e.Item1 == s)).First();
            remaining.Remove(k);

            var loop = edges.TryGetValue((k, k), out var self) ? Star(self) : new RegexNode.EmptyString();
            var incoming = edges.Where(e => e.Key.Item2 == k && e.Key.Item1 != k).ToList();
            var outgoing = edges.Where(e => e.Key.Item1 == k && e.Key.Item2 != k).ToList();
            var created = new List<string>();
            foreach (var (inKey, inNode) in incoming)
            {
                foreach (var (outKey, outNode) in outgoing)
                {
                    Add(inKey.Item1, outKey.Item2, Concat(Concat(inNode, loop), outNode));
                    created.Add($"{Show(inKey.Item1)} → {Show(outKey.Item2)} : {edges[(inKey.Item1, outKey.Item2)]}");
                }
            }
            steps?.Add(new EliminationStep(k, created));
            foreach (var key in edges.Keys.Where(e => e.Item1 == k || e.Item2 == k).ToList()) edges.Remove(key);
        }

        return edges.TryGetValue((Start, Finish), out var result) ? result : new RegexNode.EmptySet();
    }

    /// <summary>States reachable from the start that can still reach a final state.</summary>
    private static HashSet<string> LiveStates(Automaton dfa)
    {
        var reachable = new HashSet<string>();
        if (dfa.InitialState is { } s)
        {
            var queue = new Queue<string>([s.Name]);
            reachable.Add(s.Name);
            while (queue.Count > 0)
            {
                var q = queue.Dequeue();
                foreach (var t in dfa.Transitions.Where(t => t.From == q && reachable.Add(t.To))) queue.Enqueue(t.To);
            }
        }

        var productive = dfa.States.Where(x => x.IsFinal).Select(x => x.Name).ToHashSet();
        bool changed;
        do
        {
            changed = false;
            foreach (var t in dfa.Transitions.Where(t => productive.Contains(t.To) && !productive.Contains(t.From)))
            {
                changed |= productive.Add(t.From);
            }
        } while (changed);

        reachable.IntersectWith(productive);
        return reachable;
    }

    private static string Show(string state) => state == Start ? "s" : state == Finish ? "f" : state;

    private static RegexNode Word(string text) =>
        text.Select(c => (RegexNode)new RegexNode.Symbol(c)).Aggregate(Concat);

    public static RegexNode Union(RegexNode a, RegexNode b) => (a, b) switch
    {
        (RegexNode.EmptySet, _) => b,
        (_, RegexNode.EmptySet) => a,
        _ when a == b => a,
        _ => new RegexNode.Union(a, b)
    };

    public static RegexNode Concat(RegexNode a, RegexNode b) => (a, b) switch
    {
        (RegexNode.EmptySet, _) or (_, RegexNode.EmptySet) => new RegexNode.EmptySet(),
        (RegexNode.EmptyString, _) => b,
        (_, RegexNode.EmptyString) => a,
        _ => new RegexNode.Concat(a, b)
    };

    public static RegexNode Star(RegexNode a) => a switch
    {
        RegexNode.EmptySet or RegexNode.EmptyString => new RegexNode.EmptyString(),
        RegexNode.Star => a,
        _ => new RegexNode.Star(a)
    };
}
