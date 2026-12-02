using ProfAlan.Domain.Automata;
using ProfAlan.Shared.Services;

namespace ProfAlan.Features.Automata.Services;

/// <summary>
/// Keeps one work-in-progress machine per kind, plus the grammar and regex text, in localStorage
/// so a refresh or a detour to another page never loses work.
/// </summary>
public sealed class SandboxDrafts(BrowserStorage storage)
{
    // v2: drafts now start empty instead of from a worked example.
    private const string Key = "profalan.sandbox.v2";

    public sealed class Snapshot
    {
        public Dictionary<MachineKind, Automaton> Machines { get; set; } = [];
        public Dictionary<MachineKind, Guid> SavedIds { get; set; } = [];
        public string Grammar { get; set; } = "";
        public string Regex { get; set; } = "";

        /// <summary>The student's answer to each sample problem, by problem id.</summary>
        public Dictionary<string, string> ProblemAnswers { get; set; } = [];

        public HashSet<string> SolvedProblems { get; set; } = [];
    }

    private Snapshot? current;

    public async Task<Snapshot> LoadAsync()
    {
        if (current is not null) return current;
        current = await storage.GetJsonAsync<Snapshot>(Key) ?? new Snapshot();
        foreach (var kind in Enum.GetValues<MachineKind>())
        {
            if (!current.Machines.ContainsKey(kind))
            {
                current.Machines[kind] = Automaton.Blank(kind);
            }
        }

        // Turing machines are drawn as combined machines (L, R, L#, R#, ...); older drafts in the
        // δ-arrow form are replaced so the playground always uses the class notation.
        if (current.Machines.TryGetValue(MachineKind.Turing, out var tm) && !tm.IsMachineSchema)
        {
            current.Machines[MachineKind.Turing] = Automaton.Blank(MachineKind.Turing);
            current.SavedIds.Remove(MachineKind.Turing);
        }
        return current;
    }

    public async Task SaveAsync()
    {
        if (current is not null) await storage.SetJsonAsync(Key, current);
    }

    public IReadOnlyList<Automaton> FiniteMachines =>
        current is null ? [] : current.Machines.Where(p => p.Key is MachineKind.Dfa or MachineKind.Nfa).Select(p => p.Value).ToList();
}
