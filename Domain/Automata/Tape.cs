using System.Text;

namespace ProfAlan.Domain.Automata;

public sealed class Tape
{
    private readonly StringBuilder cells;

    public int Head { get; private set; }

    public Tape(string input)
    {
        // ▷#w# with the head on the last #, as in the class notation.
        cells = new StringBuilder().Append(Symbols.LeftEnd).Append(Symbols.Blank).Append(input).Append(Symbols.Blank);
        Head = cells.Length - 1;
    }

    public char Read() => cells[Head];

    public void Write(char symbol) => cells[Head] = symbol;

    public void MoveLeft()
    {
        if (Head > 0) Head--;
    }

    public void MoveRight()
    {
        Head++;
        if (Head == cells.Length) cells.Append(Symbols.Blank);
    }

    public string Contents => cells.ToString();

    public string Output => cells.ToString(1, cells.Length - 1).TrimEnd(Symbols.Blank);
}
