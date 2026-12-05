namespace ProfAlan.Domain.Automata;

public sealed class TransitionRule
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string From { get; set; } = "";
    public string To { get; set; } = "";

    public string Read { get; set; } = "";

    public string Pop { get; set; } = "";

    public string Push { get; set; } = "";

    public string Action { get; set; } = "";

    public double? Bend { get; set; }

    public string Label(MachineKind kind) => kind switch
    {
        MachineKind.Pda => $"{Symbols.Show(Read)}, {Symbols.Show(Pop)}/{Symbols.Show(Push)}",
        MachineKind.Turing => $"{Symbols.Show(Read)}/{Symbols.Show(Action)}",
        _ => Symbols.Show(Read)
    };

    public string Formal(MachineKind kind) => kind switch
    {
        MachineKind.Dfa => $"δ({From}, {Symbols.Show(Read)}) = {To}",
        MachineKind.Nfa => $"({From}, {Symbols.Show(Read)}, {To})",
        MachineKind.Pda => $"(({From}, {Symbols.Show(Read)}, {Symbols.Show(Pop)}), ({To}, {Symbols.Show(Push)}))",
        MachineKind.Turing => $"δ({From}, {Symbols.Show(Read)}) = ({To}, {Symbols.Show(Action)})",
        _ => ""
    };

    public TransitionRule Copy() => new()
    {
        Id = Id, From = From, To = To, Read = Read, Pop = Pop, Push = Push, Action = Action, Bend = Bend
    };
}
