namespace ProfAlan.Domain.Automata;

/// <summary>A function from the notes, its meaning, a before/after tape and its diagram built from L, R and writes.</summary>
public sealed record BasicMachineReference(
    string Token,
    string Name,
    string Description,
    string Before,
    string After,
    Func<Automaton> Build);

/// <summary>
/// The functions that can be used in a machine schema, each drawn the way the notes build it
/// from the primitive machines L, R and symbol writes (over Σ = {a, b}, blank #).
/// </summary>
public static class BasicMachineLibrary
{
    public static readonly IReadOnlyList<BasicMachineReference> All =
    [
        new("L#", "Left until blank", "Move left at least once, and keep moving left while the head scans a or b.",
            "#ab[#]", "[#]ab#", LeftUntilBlank),
        new("R#", "Right until blank", "Move right at least once, and keep moving right while the head scans a or b.",
            "[#]ab#", "#ab[#]", RightUntilBlank),
        new("E", "Erase", "Move left writing # over every symbol until the blank before w, then step right.",
            "#ab[#]", "#[#]##", Erase),
        new("SL", "Shift left", "Move w one cell to the left: copy each symbol into the cell before it, then blank the last cell.",
            "#ab[#]", "ab[#]#", ShiftLeft),
        new("SR", "Shift right", "Move w one cell to the right, working from its last symbol back to its first.",
            "#ab[#]", "##ab[#]", ShiftRight),
        new("C", "Copy", "Turn #w# into #w#w#: blank each symbol, carry it past two #'s, write it, then come back and restore it.",
            "#ab[#]", "#ab#ab[#]", Copy)
    ];

    private static Automaton Schema(string name, params (string Name, string Machine, double X, double Y)[] nodes)
    {
        var m = new Automaton { Kind = MachineKind.Turing, IsMachineSchema = true, Name = name, Alphabet = ['a', 'b'] };
        for (var i = 0; i < nodes.Length; i++)
        {
            m.States.Add(new StateNode { Name = nodes[i].Name, Machine = nodes[i].Machine, X = nodes[i].X, Y = nodes[i].Y, IsInitial = i == 0 });
        }
        return m;
    }

    private static void Arrow(Automaton m, string from, string read, string to) =>
        m.Transitions.Add(new TransitionRule { From = from, Read = read, To = to });

    private static Automaton LeftUntilBlank()
    {
        var m = Schema("L#", ("m0", "L", 200, 200));
        Arrow(m, "m0", "a,b", "m0");
        return m;
    }

    private static Automaton RightUntilBlank()
    {
        var m = Schema("R#", ("m0", "R", 200, 200));
        Arrow(m, "m0", "a,b", "m0");
        return m;
    }

    private static Automaton Erase()
    {
        var m = Schema("Erase", ("m0", "L", 150, 200), ("m1", "#", 380, 200), ("m2", "R", 150, 360));
        Arrow(m, "m0", "a,b", "m1");
        Arrow(m, "m1", "", "m0");
        Arrow(m, "m0", "#", "m2");
        return m;
    }

    private static Automaton ShiftLeft()
    {
        var m = Schema("Shift left", ("m0", "L#", 110, 220), ("m1", "R", 280, 220), ("m2", "L a R R", 470, 120), ("m3", "L b R R", 470, 320), ("m4", "L #", 680, 220));
        Arrow(m, "m0", "", "m1");
        Arrow(m, "m1", "a", "m2");
        Arrow(m, "m1", "b", "m3");
        foreach (var node in new[] { "m2", "m3" })
        {
            Arrow(m, node, "a", "m2");
            Arrow(m, node, "b", "m3");
            Arrow(m, node, "#", "m4");
        }
        return m;
    }

    private static Automaton ShiftRight()
    {
        var m = Schema("Shift right", ("m0", "L", 110, 220), ("m1", "R a L L", 320, 120), ("m2", "R b L L", 320, 320), ("m3", "R # R#", 560, 220));
        Arrow(m, "m0", "a", "m1");
        Arrow(m, "m0", "b", "m2");
        Arrow(m, "m0", "#", "m3");
        foreach (var node in new[] { "m1", "m2" })
        {
            Arrow(m, node, "a", "m1");
            Arrow(m, node, "b", "m2");
            Arrow(m, node, "#", "m3");
        }
        return m;
    }

    private static Automaton Copy()
    {
        var m = Schema("Copy", ("m0", "L#", 110, 220), ("m1", "R", 270, 220), ("m2", "# R# R# a L# L# a R", 520, 110), ("m3", "# R# R# b L# L# b R", 520, 330), ("m4", "R#", 760, 220));
        Arrow(m, "m0", "", "m1");
        Arrow(m, "m1", "a", "m2");
        Arrow(m, "m1", "b", "m3");
        Arrow(m, "m1", "#", "m4");
        foreach (var node in new[] { "m2", "m3" })
        {
            Arrow(m, node, "a", "m2");
            Arrow(m, node, "b", "m3");
            Arrow(m, node, "#", "m4");
        }
        return m;
    }
}
