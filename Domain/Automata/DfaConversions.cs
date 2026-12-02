using System.Text;
using ProfAlan.Domain.Regular;

namespace ProfAlan.Domain.Automata;

/// <summary>Every regular language is context-free and decidable, so a DFA converts to a PDA and to a Turing machine.</summary>
public static class DfaConversions
{
    /// <summary>The DFA with a stack it never uses: Δ has ((q, a, e), (p, e)) for each arrow.</summary>
    public static Automaton ToPda(Dfa dfa, string name = "PDA")
    {
        var m = dfa.ToAutomaton(MachineKind.Pda, name);
        m.StackAlphabet = [];
        return m;
    }

    /// <summary>
    /// A Turing machine in the class notation: > L# moves to the start, then one R node per DFA
    /// state reads the next symbol. On # the machine erases the tape and writes Y if the DFA state
    /// is final, N if not.
    /// </summary>
    public static Automaton ToTuringMachine(Dfa dfa, string name = "Turing machine")
    {
        var m = new Automaton { Kind = MachineKind.Turing, IsMachineSchema = true, Name = name, Alphabet = dfa.Alphabet.ToList() };
        const double gap = 170;
        var reachable = Reachable(dfa);
        m.States.Add(new StateNode { Name = "start", Machine = "L#", X = 110, Y = 220, IsInitial = true });
        for (var i = 0; i < reachable.Count; i++)
        {
            m.States.Add(new StateNode { Name = $"m{reachable[i]}", Machine = "R", X = 195 + i * gap, Y = 220 });
        }
        var anyFinal = reachable.Any(dfa.Accepting.Contains);
        var anyReject = reachable.Any(q => !dfa.Accepting.Contains(q));
        if (anyFinal) m.States.Add(new StateNode { Name = "yes", Machine = "R# E Y R", X = 195 + reachable.Count * gap, Y = 220 });
        if (anyReject) m.States.Add(new StateNode { Name = "no", Machine = "E N R", X = 195 + (reachable.Count - 1) * gap / 2, Y = 400 });

        m.Transitions.Add(new TransitionRule { From = "start", To = $"m{dfa.Start}", Read = "" });
        foreach (var q in reachable)
        {
            foreach (var group in dfa.Alphabet.GroupBy(c => dfa.Next(q, c)))
            {
                m.Transitions.Add(new TransitionRule { From = $"m{q}", To = $"m{group.Key}", Read = MachineSchema.ArrowLabel(group) });
            }
            m.Transitions.Add(new TransitionRule { From = $"m{q}", To = dfa.Accepting.Contains(q) ? "yes" : "no", Read = "#" });
        }
        return m;
    }

    /// <summary>The DFA as a small program: a state variable and a switch per symbol, the usual way an FSM is coded.</summary>
    public static string ToCode(Dfa dfa, string name = "Accepts")
    {
        var reachable = Reachable(dfa);
        var dead = dfa.DeadStates();
        var code = new StringBuilder();
        code.AppendLine($"static bool {name}(string w)");
        code.AppendLine("{");
        code.AppendLine($"    var state = {dfa.Start};");
        code.AppendLine("    foreach (var c in w)");
        code.AppendLine("    {");
        code.AppendLine("        state = (state, c) switch");
        code.AppendLine("        {");
        foreach (var q in reachable)
        {
            foreach (var c in dfa.Alphabet)
            {
                code.AppendLine($"            ({q}, '{c}') => {dfa.Next(q, c)},");
            }
        }
        code.AppendLine("            _ => -1");
        code.AppendLine("        };");
        if (dead.Count > 0) code.AppendLine($"        if ({string.Join(" || ", dead.Select(d => $"state == {d}"))}) return false; // dead state");
        code.AppendLine("        if (state == -1) return false; // a symbol outside Σ");
        code.AppendLine("    }");
        code.AppendLine($"    return {string.Join(" || ", dfa.Accepting.Where(reachable.Contains).Select(f => $"state == {f}").DefaultIfEmpty("false"))};");
        code.Append('}');
        return code.ToString();
    }

    private static List<int> Reachable(Dfa dfa)
    {
        var order = new List<int> { dfa.Start };
        for (var i = 0; i < order.Count; i++)
        {
            foreach (var c in dfa.Alphabet)
            {
                var next = dfa.Next(order[i], c);
                if (!order.Contains(next)) order.Add(next);
            }
        }
        return order;
    }
}
