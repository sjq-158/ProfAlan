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
        new("L#", "Left until blank", "Move left, and keep moving left while the head scans a or b. It stops on the first # to the left.",
            "#ab[#]", "[#]ab#", LeftUntilBlank),
        new("R#", "Right until blank", "Move right, and keep moving right while the head scans a or b. It stops on the first # to the right.",
            "[#]ab#", "#ab[#]", RightUntilBlank),
        new("E", "Erase", "Move left; on any symbol σ ≠ # write # and repeat. On # step right.",
            "#ab[#]", "#[#]##", Erase),
        new("SL", "Shift left", "Go to the # before w. For each symbol σ, step back, write σ there and come forward. At the end, blank the last cell.",
            "#ab[#]", "ab[#]#", ShiftLeft),
        new("SR", "Shift right", "From the right end, for each symbol σ step forward, write σ and come back. At the # before w, blank the first cell and run R#.",
            "#ab[#]", "##ab[#]", ShiftRight),
        new("C", "Copy", "For each symbol σ of w: blank it, go past two #'s with R²#, write σ, come back with L²# and restore σ. On # finish with R#.",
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
        var m = Schema("L#", ("m0", "L", 200, 160), ("m1", "#", 200, 300));
        Arrow(m, "m0", "a,b", "m0");
        Arrow(m, "m0", "#", "m1");
        return m;
    }

    private static Automaton RightUntilBlank()
    {
        var m = Schema("R#", ("m0", "R", 200, 160), ("m1", "#", 200, 300));
        Arrow(m, "m0", "a,b", "m0");
        Arrow(m, "m0", "#", "m1");
        return m;
    }

    private static Automaton Erase()
    {
        var m = Schema("Erase", ("m0", "L", 150, 180), ("m1", "#", 400, 180), ("m2", "R", 150, 320));
        Arrow(m, "m0", "σ≠#", "m1");
        Arrow(m, "m1", "", "m0");
        Arrow(m, "m0", "#", "m2");
        return m;
    }

    private static Automaton ShiftLeft()
    {
        var m = Schema("Shift left", ("m0", "L#", 110, 180), ("m1", "R", 190, 180), ("m2", "L σ R", 420, 180), ("m3", "L #", 190, 330));
        Arrow(m, "m0", "", "m1");
        Arrow(m, "m1", "σ", "m2");
        Arrow(m, "m2", "", "m1");
        Arrow(m, "m1", "#", "m3");
        return m;
    }

    private static Automaton ShiftRight()
    {
        var m = Schema("Shift right", ("m0", "L", 150, 180), ("m1", "R σ L", 400, 180), ("m2", "R # R#", 150, 330));
        Arrow(m, "m0", "σ", "m1");
        Arrow(m, "m1", "", "m0");
        Arrow(m, "m0", "#", "m2");
        return m;
    }

    private static Automaton Copy()
    {
        var m = Schema("Copy", ("m0", "L#", 110, 180), ("m1", "R", 190, 180), ("m2", "# R²# σ L²# σ", 470, 180), ("m3", "R#", 190, 330));
        Arrow(m, "m0", "", "m1");
        Arrow(m, "m1", "σ", "m2");
        Arrow(m, "m2", "", "m1");
        Arrow(m, "m1", "#", "m3");
        return m;
    }
}
