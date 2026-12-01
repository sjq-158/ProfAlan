namespace ProfAlan.Domain.Automata;

/// <summary>
/// Runs a Turing machine drawn as a machine schema. Each node runs its basic machines in order;
/// the symbol then under the head picks the outgoing arrow (an unlabelled arrow matches any
/// symbol), and the machine halts when no arrow matches. A decider answers by leaving Y or N on
/// the tape; a machine that halts without writing either is treated as semideciding.
/// </summary>
public sealed class MachineSchemaEngine(Automaton machine) : IMachineEngine
{
    public const int StepBudget = 10_000;

    public IReadOnlyList<DefinitionIssue> Validate()
    {
        var issues = DefinitionChecks.Common(machine);
        if (issues.HasErrors()) return issues;

        if (machine.Alphabet.Contains(MachineSchema.Blank))
        {
            issues.Add(DefinitionIssue.Error("# is the blank symbol and cannot be an input symbol."));
        }

        foreach (var node in machine.States)
        {
            if (!MachineSchema.TryParse(node.Machine, out _, out var error))
            {
                issues.Add(DefinitionIssue.Error($"Node {node.Name}: {error}"));
            }
        }

        foreach (var group in machine.Transitions.GroupBy(t => t.From))
        {
            var label = Label(group.Key);
            if (group.Any(t => t.Read.Length == 0) && group.Count() > 1)
            {
                issues.Add(DefinitionIssue.Error($"{label} has an unlabelled arrow (any symbol) and other arrows, so the next machine is not determined."));
            }
            foreach (var clash in group.SelectMany(t => MachineSchema.ArrowSymbols(t.Read)).GroupBy(c => c).Where(g => g.Count() > 1))
            {
                issues.Add(DefinitionIssue.Error($"{label} has two arrows labelled {clash.Key}; each scanned symbol must lead to one machine."));
            }
        }

        var anySigmaArrow = machine.Transitions.Any(t => MachineSchema.ArrowSymbols(t.Read).Contains(MachineSchema.Sigma));
        foreach (var node in machine.States)
        {
            if (!anySigmaArrow && MachineSchema.TryParse(node.Machine, out var parts, out _) && parts.Any(p => p.Token == "σ"))
            {
                issues.Add(DefinitionIssue.Error($"{Label(node.Name)} writes σ, but no arrow is labelled σ, so there is no symbol to remember."));
            }
        }

        var writesAnswer = machine.States.Any(s => MachineSchema.TryParse(s.Machine, out var parts, out _) &&
                                                   parts.Any(p => p.Token is "Y" or "N"));
        if (!writesAnswer)
        {
            issues.Add(DefinitionIssue.Warning("No node writes Y or N, so the machine only semidecides: halting means acceptance."));
        }

        return issues;
    }

    private string Label(string name) => machine.FindState(name) is { } s ? $"Node {MachineSchema.Normalize(s.Machine)} ({s.Name})" : name;

    public ComputationResult Run(string input)
    {
        if (DefinitionChecks.CheckInput(machine, input) is { } bad) return ComputationResult.Invalid(bad);
        if (machine.InitialState is not { } start) return ComputationResult.Invalid("The machine has no start node.");

        var tape = new SchemaTape(input);
        var path = new List<Configuration> { Snapshot(start.Name, tape, null) };
        var node = start;
        string? arrivedBy = null;
        char? remembered = null;
        var steps = 0;

        while (true)
        {
            if (!MachineSchema.TryParse(node.Machine, out var parts, out var error))
            {
                return ComputationResult.Invalid($"Node {node.Name}: {error}");
            }

            var current = node;
            var overBudget = false;
            foreach (var part in parts)
            {
                tape.Run(part.Token, remembered, () =>
                {
                    path.Add(Snapshot(current.Name, tape, arrivedBy));
                    arrivedBy = null;
                    overBudget |= ++steps >= StepBudget;
                }, () => overBudget);
                if (overBudget)
                {
                    return new ComputationResult(Verdict.DidNotHalt, path,
                        $"The machine did not halt within {StepBudget:N0} steps. It may loop forever on this input.");
                }
            }

            var scanned = tape.Scanned;
            var arrows = machine.Transitions.Where(t => t.From == node.Name).ToList();
            var next = arrows.FirstOrDefault(t => MachineSchema.ArrowSymbols(t.Read).Contains(scanned))
                       ?? arrows.FirstOrDefault(t => MachineSchema.Matches(MachineSchema.ArrowSymbols(t.Read), scanned))
                       ?? arrows.FirstOrDefault(t => t.Read.Length == 0);
            if (next is not null && MachineSchema.ArrowSymbols(next.Read).Contains(MachineSchema.Sigma) && !MachineSchema.ArrowSymbols(next.Read).Contains(scanned))
            {
                remembered = scanned;
            }

            if (next is null || machine.FindState(next.To) is not { } target)
            {
                return Halt(path, tape, scanned, node);
            }

            node = target;
            arrivedBy = next.Id;
            if (++steps >= StepBudget)
            {
                return new ComputationResult(Verdict.DidNotHalt, path,
                    $"The machine did not halt within {StepBudget:N0} steps. It may loop forever on this input.");
            }
            path.Add(Snapshot(node.Name, tape, arrivedBy));
            arrivedBy = null;
        }
    }

    private static ComputationResult Halt(List<Configuration> path, SchemaTape tape, char scanned, StateNode node)
    {
        var content = tape.Contents.Trim(MachineSchema.Blank);
        var lastAnswer = tape.Contents.LastOrDefault(c => c is MachineSchema.Yes or MachineSchema.No);
        var where = $"No arrow from {MachineSchema.Normalize(node.Machine)} is labelled {scanned}, so the machine halts.";
        return lastAnswer switch
        {
            MachineSchema.Yes => new ComputationResult(Verdict.Accepted, path, $"{where} The tape reads {Show(content)}: accepted (Y)."),
            MachineSchema.No => new ComputationResult(Verdict.Rejected, path, $"{where} The tape reads {Show(content)}: rejected (N)."),
            _ => new ComputationResult(Verdict.Accepted, path, $"{where} It halted without writing Y or N, so it semidecides w. Tape: {Show(content)}.")
        };
    }

    private static string Show(string content) => content.Length == 0 ? "#" : $"#{content}#";

    private static Configuration Snapshot(string node, SchemaTape tape, string? ruleId) =>
        new(node, Tape: tape.Contents, Head: tape.Head, RuleId: ruleId);

    /// <summary>A tape that grows in both directions, with # as the blank.</summary>
    private sealed class SchemaTape
    {
        private readonly List<char> cells;

        public SchemaTape(string input)
        {
            cells = [MachineSchema.Blank, .. input, MachineSchema.Blank];
            Head = cells.Count - 1;
        }

        public int Head { get; private set; }
        public char Scanned => cells[Head];
        public string Contents => new(cells.ToArray());

        /// <summary>Runs one basic machine, calling <paramref name="step"/> after every move or write.</summary>
        public void Run(string token, char? sigma, Action step, Func<bool> stop)
        {
            switch (token)
            {
                case "R":
                    Right();
                    step();
                    break;
                case "L":
                    Left();
                    step();
                    break;
                case "R#":
                    do
                    {
                        Right();
                        step();
                    } while (Scanned != MachineSchema.Blank && !stop());
                    break;
                case "L#":
                    do
                    {
                        Left();
                        step();
                    } while (Scanned != MachineSchema.Blank && !stop());
                    break;
                case "E":
                    var first = cells.FindIndex(c => c != MachineSchema.Blank);
                    for (var i = 0; i < cells.Count; i++) cells[i] = MachineSchema.Blank;
                    if (first >= 0) Head = first;
                    step();
                    break;
                case "SL":
                {
                    var start = BlockStart();
                    if (start == Head)
                    {
                        Left();
                        step();
                        break;
                    }
                    for (var i = start; i < Head; i++) cells[i - 1] = cells[i];
                    cells[Head - 1] = MachineSchema.Blank;
                    Head--;
                    step();
                    break;
                }
                case "SR":
                {
                    var start = BlockStart();
                    if (Head + 1 == cells.Count) cells.Add(MachineSchema.Blank);
                    for (var i = Head; i > start; i--) cells[i] = cells[i - 1];
                    cells[start] = MachineSchema.Blank;
                    Right();
                    step();
                    break;
                }
                case "C":
                {
                    var start = BlockStart();
                    var word = cells.GetRange(start, Head - start);
                    foreach (var symbol in word)
                    {
                        Right();
                        cells[Head] = symbol;
                        step();
                    }
                    Right();
                    step();
                    break;
                }
                case "σ":
                    if (sigma is { } remembered) cells[Head] = remembered;
                    step();
                    break;
                default:
                    cells[Head] = token[0];
                    step();
                    break;
            }
        }

        /// <summary>First cell of the string that ends just left of the head, as in #w# with the head on the last #.</summary>
        private int BlockStart()
        {
            var start = Head;
            while (start > 0 && cells[start - 1] != MachineSchema.Blank) start--;
            if (start == 0)
            {
                cells.Insert(0, MachineSchema.Blank);
                Head++;
                start++;
            }
            return start;
        }

        private void Right()
        {
            Head++;
            if (Head == cells.Count) cells.Add(MachineSchema.Blank);
        }

        private void Left()
        {
            if (Head == 0) cells.Insert(0, MachineSchema.Blank);
            else Head--;
        }
    }
}
