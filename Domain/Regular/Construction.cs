using ProfAlan.Domain.Automata;

namespace ProfAlan.Domain.Regular;

/// <summary>
/// The closure constructions from the textbook, drawn as NFAs with e-moves: union (a new start
/// with e-arrows to both machines), concatenation (e-arrows from the first machine's final states
/// to the second's start) and Kleene star (a new final start state and e-arrows back).
/// Complement and intersection need a DFA and are done with <see cref="Dfa"/>.
/// </summary>
public static class Construction
{
    public static Automaton Union(Automaton first, Automaton second)
    {
        var m = Shell("Union M₁ + M₂", first, second);
        var a = CopyInto(m, first, "p", 0);
        var b = CopyInto(m, second, "r", 1);
        var s = AddState(m, "s", initial: true);
        Link(m, s, a.Start);
        Link(m, s, b.Start);
        m.ArrangeLeftToRight();
        return m;
    }

    public static Automaton Concat(Automaton first, Automaton second)
    {
        var m = Shell("Concatenation M₁M₂", first, second);
        var a = CopyInto(m, first, "p", 0);
        var b = CopyInto(m, second, "r", 1);
        foreach (var f in a.Finals)
        {
            m.FindState(f)!.IsFinal = false;
            Link(m, f, b.Start);
        }
        m.FindState(a.Start)!.IsInitial = true;
        m.ArrangeLeftToRight();
        return m;
    }

    public static Automaton Star(Automaton machine)
    {
        var m = Shell("Kleene star M*", machine);
        var a = CopyInto(m, machine, "p", 0);
        var s = AddState(m, "s", initial: true);
        m.FindState(s)!.IsFinal = true;
        Link(m, s, a.Start);
        foreach (var f in a.Finals) Link(m, f, a.Start);
        m.ArrangeLeftToRight();
        return m;
    }

    private static Automaton Shell(string name, params Automaton[] parts) => new()
    {
        Kind = MachineKind.Nfa,
        Name = name,
        Alphabet = parts.SelectMany(p => p.Alphabet).Distinct().OrderBy(c => c).ToList()
    };

    private static (string Start, List<string> Finals) CopyInto(Automaton target, Automaton source, string prefix, int row)
    {
        string Rename(string state) => $"{prefix}{source.States.FindIndex(s => s.Name == state)}";
        foreach (var state in source.States)
        {
            target.States.Add(new StateNode { Name = Rename(state.Name), IsFinal = state.IsFinal, Y = row });
        }
        foreach (var rule in source.Transitions)
        {
            target.Transitions.Add(new TransitionRule { From = Rename(rule.From), To = Rename(rule.To), Read = rule.Read });
        }
        var start = source.InitialState is { } s ? Rename(s.Name) : Rename(source.States[0].Name);
        return (start, source.States.Where(q => q.IsFinal).Select(q => Rename(q.Name)).ToList());
    }

    private static string AddState(Automaton m, string name, bool initial)
    {
        m.States.Insert(0, new StateNode { Name = name, IsInitial = initial });
        return name;
    }

    private static void Link(Automaton m, string from, string to) =>
        m.Transitions.Add(new TransitionRule { From = from, To = to, Read = "" });
}
