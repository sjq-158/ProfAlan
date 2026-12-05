namespace ProfAlan.Domain.Automata;

public static class Symbols
{
    public const string Empty = "e";
    public const char Blank = '#';
    public const char LeftEnd = '▷';
    // Moves are written L and R, as in the class notes.
    public const string MoveLeft = "L";
    public const string MoveRight = "R";

    public static bool IsEmpty(string? s) => string.IsNullOrEmpty(s) || s is Empty or "ε";

    public static string Normalize(string? s) => IsEmpty(s) ? "" : s!.Trim();

    public static string Show(string? s) => IsEmpty(s) ? Empty : s!;

    public static bool IsMove(string? action) => NormalizeAction(action) is MoveLeft or MoveRight;

    public static string NormalizeAction(string? action) => action?.Trim() switch
    {
        "L" or "l" or "<" or "<-" or "←" => MoveLeft,
        "R" or "r" or ">" or "->" or "→" => MoveRight,
        "_" or "#" or "B" => Blank.ToString(),
        var other => other ?? ""
    };

    public static char NormalizeTapeSymbol(char c) => c is '_' or '#' ? Blank : c;

    public static bool IsReserved(char c) => c is Blank or LeftEnd or 'e' or 'ε';
}
