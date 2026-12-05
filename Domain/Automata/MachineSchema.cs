namespace ProfAlan.Domain.Automata;

public sealed record BasicMachine(string Token, string Description)
{
    public bool IsWrite => Token.Length == 1 && !MachineSchema.Macros.ContainsKey(Token);
}

public sealed record MachineGroup(string Token, int Count)
{
    public bool IsMove => Token is "R" or "L" or "R#" or "L#";
    public string Letter => IsMove ? Token[..1] : Token;
    public bool UntilBlank => Token is "R#" or "L#";
}

public static class MachineSchema
{
    public const char Blank = '#';
    public const char Yes = 'Y';
    public const char No = 'N';
    public const char Sigma = 'σ';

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

    private const string Superscripts = "⁰¹²³⁴⁵⁶⁷⁸⁹";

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

            if (source[i] is 'R' or 'L')
            {
                var j = i + 1;
                var power = ReadPower(source, ref j);
                var untilBlank = j < source.Length && source[j] == Blank;
                if (untilBlank) j++;
                power ??= ReadPower(source, ref j);
                if (power is 0 or > 99)
                {
                    error = $"{source[i..j]} needs a power from 1 to 99.";
                    machines.Clear();
                    return false;
                }
                var token = untilBlank ? $"{source[i]}#" : source[i].ToString();
                for (var k = 0; k < (power ?? 1); k++) machines.Add(new BasicMachine(token, Macros[token]));
                i = j;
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
                : new BasicMachine(one, one[0] == Sigma ? "write σ, the symbol remembered from the arrow" : $"write {one}"));
            i++;
        }

        if (machines.Count == 0) error = "The node has no machine. Use R, L, R#, L#, E, a symbol to write, Y or N.";
        return error is null;
    }

    private static int? ReadPower(string source, ref int at)
    {
        var digits = "";
        if (at < source.Length && source[at] == '^')
        {
            var j = at + 1;
            while (j < source.Length && char.IsAsciiDigit(source[j])) digits += source[j++];
            if (digits.Length == 0) return null;
            at = j;
        }
        else
        {
            while (at < source.Length && Superscripts.IndexOf(source[at]) is var d and >= 0)
            {
                digits += (char)('0' + d);
                at++;
            }
        }
        return digits.Length == 0 ? null : int.Parse(digits[..Math.Min(digits.Length, 3)]);
    }

    public static IReadOnlyList<MachineGroup> Groups(string text)
    {
        if (!TryParse(text, out var machines, out _)) return [new MachineGroup((text ?? "").Trim(), 1)];
        var groups = new List<MachineGroup>();
        foreach (var token in machines.Select(m => m.Token))
        {
            if (groups.Count > 0 && groups[^1].Token == token && groups[^1].IsMove) groups[^1] = groups[^1] with { Count = groups[^1].Count + 1 };
            else groups.Add(new MachineGroup(token, 1));
        }
        return groups;
    }

    public static string Superscript(int n) => string.Concat(n.ToString().Select(c => Superscripts[c - '0']));

    public static string Normalize(string text) =>
        TryParse(text, out _, out _)
            ? string.Join(" ", Groups(text).Select(g => g.Count == 1 ? g.Token : $"{g.Letter}{Superscript(g.Count)}{(g.UntilBlank ? "#" : "")}"))
            : (text ?? "").Trim();

    public static IReadOnlyList<char> ArrowSymbols(string label) =>
        (label ?? "").Replace("⊔", "#").Replace("σ≠#", "σ").Replace("σ!=#", "σ")
            .Where(c => !char.IsWhiteSpace(c) && c != ',').Distinct().ToList();

    public static string ArrowLabel(IEnumerable<char> symbols) => string.Join(",", symbols.Distinct());

    public static string ShowArrow(string label) => label.Contains("σ≠#")
        ? label.Replace(",", ", ")
        : string.Join(", ", ArrowSymbols(label));

    public static bool Matches(IReadOnlyList<char> symbols, char scanned) =>
        symbols.Contains(scanned) || (scanned != Blank && symbols.Contains(Sigma));

    public static IReadOnlyList<char> TapeSymbols(Automaton machine)
    {
        var symbols = new List<char>(machine.Alphabet) { Blank };
        foreach (var node in machine.States)
        {
            if (TryParse(node.Machine, out var parts, out _))
            {
                symbols.AddRange(parts.Where(p => p.IsWrite && p.Token[0] is not (Yes or No or Sigma)).Select(p => p.Token[0]));
            }
        }
        symbols.Add(Sigma);
        return symbols.Distinct().ToList();
    }
}
