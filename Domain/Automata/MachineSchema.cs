namespace ProfAlan.Domain.Automata;

/// <summary>One basic machine in a schema node, such as R, L# or "write a".</summary>
public sealed record BasicMachine(string Token, string Description)
{
    public bool IsWrite => Token.Length == 1 && !MachineSchema.Macros.ContainsKey(Token);
}

/// <summary>
/// The combined-machine notation used in class: a Turing machine is drawn as a graph of basic
/// machines. The tape starts as #w# with the head on the last #, and a decider finishes by
/// erasing the tape and writing Y or N.
/// </summary>
public static class MachineSchema
{
    public const char Blank = '#';
    public const char Yes = 'Y';
    public const char No = 'N';

    /// <summary>The basic machines that are not plain "write this symbol" machines.</summary>
    public static readonly IReadOnlyDictionary<string, string> Macros = new Dictionary<string, string>
    {
        ["R"] = "move right one cell",
        ["L"] = "move left one cell",
        ["R#"] = "move right until the head is on #",
        ["L#"] = "move left until the head is on #",
        ["E"] = "erase the tape and stop on its first cell",
        ["SL"] = "shift the string left of the head one cell to the left",
        ["SR"] = "shift the string left of the head one cell to the right",
        ["C"] = "copy the string left of the head after it, as #w#w#"
    };

    /// <summary>The tokens offered in the palette and the inspector, in the order they are taught.</summary>
    public static readonly IReadOnlyList<string> Palette = ["R", "L", "R#", "L#", "E", "Y", "N", "SL", "SR", "C"];

    /// <summary>Splits "R# E Y R" (spaces optional between macros) into basic machines.</summary>
    public static bool TryParse(string text, out List<BasicMachine> machines, out string? error)
    {
        machines = [];
        error = null;
        var source = (text ?? "").Replace("⊔", "#").Replace("Ⓨ", "Y").Replace("Ⓝ", "N");
        var i = 0;
        while (i < source.Length)
        {
            if (char.IsWhiteSpace(source[i]) || source[i] == ',')
            {
                i++;
                continue;
            }

            var two = i + 1 < source.Length ? source.Substring(i, 2) : "";
            if (Macros.ContainsKey(two))
            {
                machines.Add(new BasicMachine(two, Macros[two]));
                i += 2;
                continue;
            }

            var one = source[i].ToString();
            machines.Add(Macros.TryGetValue(one, out var description)
                ? new BasicMachine(one, description)
                : new BasicMachine(one, $"write {one}"));
            i++;
        }

        if (machines.Count == 0) error = "The node has no machine. Use R, L, R#, L#, E, a symbol to write, Y or N.";
        return error is null;
    }

    /// <summary>Normalises a node's text so equal machines always read the same, e.g. "R#EYR" → "R# E Y R".</summary>
    public static string Normalize(string text) =>
        TryParse(text, out var machines, out _) ? string.Join(" ", machines.Select(m => m.Token)) : text.Trim();

    /// <summary>The symbols an arrow is labelled with; an empty label means "on any symbol".</summary>
    public static IReadOnlyList<char> ArrowSymbols(string label) =>
        (label ?? "").Replace("⊔", "#").Where(c => !char.IsWhiteSpace(c) && c != ',').Distinct().ToList();

    public static string ArrowLabel(IEnumerable<char> symbols) => string.Join(",", symbols.Distinct());

    /// <summary>The symbols an arrow can be labelled with: Σ, the blank, and anything a node writes.</summary>
    public static IReadOnlyList<char> TapeSymbols(Automaton machine)
    {
        var symbols = new List<char>(machine.Alphabet) { Blank };
        foreach (var node in machine.States)
        {
            if (TryParse(node.Machine, out var parts, out _))
            {
                symbols.AddRange(parts.Where(p => p.IsWrite && p.Token[0] is not (Yes or No)).Select(p => p.Token[0]));
            }
        }
        return symbols.Distinct().ToList();
    }
}
