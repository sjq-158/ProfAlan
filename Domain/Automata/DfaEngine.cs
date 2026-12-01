namespace ProfAlan.Domain.Automata;

/// <summary>M = (K, Σ, δ, s, F) with δ : K × Σ → K.</summary>
public sealed class DfaEngine(Automaton machine) : IMachineEngine
{
    public IReadOnlyList<DefinitionIssue> Validate()
    {
        var issues = DefinitionChecks.Common(machine);
        if (issues.HasErrors()) return issues;

        var sigma = $"Σ = {{{string.Join(", ", machine.Alphabet)}}}";

        foreach (var rule in machine.Transitions.Where(r => r.Read.Length != 1 || !machine.Alphabet.Contains(r.Read[0])))
        {
            issues.Add(DefinitionIssue.Error(
                $"The arrow from {rule.From} to {rule.To} reads \"{Symbols.Show(rule.Read)}\". Each arrow in a DFA must read exactly one symbol of {sigma}."));
        }

        foreach (var clash in machine.Transitions.GroupBy(r => (r.From, r.Read)).Where(g => g.Select(r => r.To).Distinct().Count() > 1))
        {
            var targets = JoinWithAnd(clash.Select(r => r.To).Distinct().ToList());
            issues.Add(DefinitionIssue.Error(
                $"{clash.Key.From} has more than one arrow for {Symbols.Show(clash.Key.Read)} (to {targets}). A DFA needs exactly one, so the next state is never a choice."));
        }

        var gaps = machine.States
            .Select(q => (State: q.Name, Symbols: machine.Alphabet
                .Where(a => !machine.Transitions.Any(t => t.From == q.Name && t.Read == a.ToString()))
                .Select(a => a.ToString())
                .ToList()))
            .Where(g => g.Symbols.Count > 0)
            .ToList();
        if (gaps.Count > 0)
        {
            var listed = gaps.Take(4).Select(g => g.Symbols.Count == 1
                ? $"{g.State} has no arrow for {g.Symbols[0]}"
                : $"{g.State} has no arrows for {JoinWithAnd(g.Symbols)}");
            var rest = gaps.Count > 4 ? $"; {gaps.Count - 4} more states are also incomplete" : "";
            issues.Add(DefinitionIssue.Error(
                $"Missing transitions: {string.Join("; ", listed)}{rest}. Every state needs one arrow for each symbol of {sigma}, so add them or send them to a dead state.",
                IssueFix.AddDeadState));
        }

        if (!machine.States.Any(s => s.IsFinal))
        {
            issues.Add(DefinitionIssue.Warning("No final state is marked, so this DFA accepts no strings (L(M) = ∅)."));
        }

        return issues;
    }

    private static string JoinWithAnd(IReadOnlyList<string> items) => items.Count switch
    {
        1 => items[0],
        2 => $"{items[0]} and {items[1]}",
        _ => $"{string.Join(", ", items.Take(items.Count - 1))} and {items[^1]}"
    };

    public ComputationResult Run(string input)
    {
        if (DefinitionChecks.CheckInput(machine, input) is { } bad) return ComputationResult.Invalid(bad);
        if (machine.InitialState is not { } start) return ComputationResult.Invalid("The machine has no initial state.");

        var current = start.Name;
        var path = new List<Configuration> { new(current, input, 0) };

        for (var i = 0; i < input.Length; i++)
        {
            var rule = machine.Transitions.FirstOrDefault(t => t.From == current && t.Read == input[i].ToString());
            if (rule is null)
            {
                return new ComputationResult(Verdict.Rejected, path,
                    $"{current} has no arrow for {input[i]}, so the computation stops and w is rejected.");
            }

            current = rule.To;
            path.Add(new Configuration(current, input, i + 1, RuleId: rule.Id));
        }

        var accepted = machine.FindState(current)?.IsFinal == true;
        return new ComputationResult(
            accepted ? Verdict.Accepted : Verdict.Rejected,
            path,
            accepted
                ? $"(s, w) ⊢* ({current}, e) and {current} ∈ F."
                : $"Input consumed in {current}, which is not in F.");
    }
}
