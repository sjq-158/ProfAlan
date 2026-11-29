namespace ProfAlan.Tests;

public class StepNarratorTests
{
    [Fact]
    public void Narrates_a_dfa_run_like_a_textbook_solution()
    {
        var m = Machines.StartsWithAEndsWithBb();
        var result = new DfaEngine(m).Run("abb");

        var start = StepNarrator.Describe(m, result, 0);
        Assert.Equal("(q0, abb)", start.Yield);
        Assert.StartsWith("Start in q0", start.Explanation);

        var first = StepNarrator.Describe(m, result, 1);
        Assert.Equal("(q0, abb) ⊢ (q1, bb)", first.Yield);
        Assert.Equal("Read a in q0 and move to q1.", first.Explanation);

        var last = StepNarrator.Describe(m, result, result.Path.Count - 1);
        Assert.Equal(last.LastStep, last.Step);
        Assert.Contains(result.Explanation, last.Explanation);
    }

    [Fact]
    public void Narrates_stack_operations_for_a_pda()
    {
        var m = Machines.AnBn();
        var result = new PdaEngine(m).Run("ab");
        var steps = Enumerable.Range(1, result.Path.Count - 1).Select(i => StepNarrator.Describe(m, result, i).Explanation).ToList();

        Assert.Contains(steps, s => s.Contains("push a"));
        Assert.Contains(steps, s => s.Contains("pop a"));
    }
}
