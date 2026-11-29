namespace ProfAlan.Domain.Automata;

/// <summary>One step of a computation, written the way a textbook solution walks through it.</summary>
public sealed record StepNote(int Step, int LastStep, string Yield, string Explanation);

public static class StepNarrator
{
    public static StepNote Describe(Automaton machine, ComputationResult result, int index)
    {
        var last = result.Path.Count - 1;
        var current = result.Path[index];
        var now = ConfigurationNotation.Format(machine.Kind, current);

        if (index == 0)
        {
            var start = machine.Kind switch
            {
                MachineKind.Turing => $"Start in {current.State} with the head on the blank right after ▷.",
                MachineKind.Pda => $"Start in {current.State} with w = {Symbols.Show(current.Input)} and an empty stack.",
                _ => $"Start in {current.State} with w = {Symbols.Show(current.Input)}."
            };
            return new StepNote(0, last, now, Finish(start, result, index == last));
        }

        var before = ConfigurationNotation.Format(machine.Kind, result.Path[index - 1]);
        var rule = machine.Transitions.FirstOrDefault(t => t.Id == current.RuleId);
        var text = rule is null ? $"Move to {current.State}." : Explain(machine.Kind, rule);
        return new StepNote(index, last, $"{before} ⊢ {now}", Finish(text, result, index == last));
    }

    private static string Explain(MachineKind kind, TransitionRule rule) => kind switch
    {
        MachineKind.Pda => $"In {rule.From}, {Part("read", rule.Read)}, {Part("pop", rule.Pop)} and {Part("push", rule.Push)}, then go to {rule.To}.",
        MachineKind.Turing => $"Scan {rule.Read} in {rule.From}, {TapeAction(rule.Action)}, and enter {rule.To}.",
        _ when Symbols.IsEmpty(rule.Read) => $"Follow the e-arrow from {rule.From} to {rule.To} without reading input.",
        _ => $"Read {rule.Read} in {rule.From} and move to {rule.To}."
    };

    private static string Part(string verb, string symbols) => Symbols.IsEmpty(symbols) ? $"{verb} nothing" : $"{verb} {symbols}";

    private static string TapeAction(string action) => action switch
    {
        Symbols.MoveLeft => "move the head left",
        Symbols.MoveRight => "move the head right",
        _ => $"write {action}"
    };

    private static string Finish(string text, ComputationResult result, bool isLast) =>
        isLast && !string.IsNullOrWhiteSpace(result.Explanation) ? $"{text} {result.Explanation}" : text;
}
