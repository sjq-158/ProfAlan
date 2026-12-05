namespace ProfAlan.Domain.Automata;

public sealed class StateNode
{
    public string Name { get; set; } = "";
    public double X { get; set; }
    public double Y { get; set; }
    public bool IsInitial { get; set; }

    public bool IsFinal { get; set; }

    public bool IsHalting { get; set; }

    public string Machine { get; set; } = "";
}
