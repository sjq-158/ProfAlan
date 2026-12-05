using ProfAlan.Domain.Grammars;
using ProfAlan.Domain.Problems;
using ProfAlan.Domain.Regular;

namespace ProfAlan.Tests;

public class SampleProblemTests
{
    public static TheoryData<string> Ids()
    {
        var data = new TheoryData<string>();
        foreach (var p in SampleProblemLibrary.All) data.Add(p.Id);
        return data;
    }

    [Fact]
    public void Every_topic_has_ten_practice_questions_with_unique_ids()
    {
        Assert.Equal(14, SampleProblemLibrary.Lessons.Count);
        foreach (var lesson in SampleProblemLibrary.Lessons) Assert.Equal(10, SampleProblemLibrary.All.Count(p => p.Lesson == lesson.Code));
        Assert.Equal(SampleProblemLibrary.All.Count, SampleProblemLibrary.All.Select(p => p.Id).Distinct().Count());
    }

    [Theory]
    [MemberData(nameof(Ids))]
    public void Model_answers_and_given_diagrams_describe_the_language(string id)
    {
        var problem = SampleProblemLibrary.Find(id)!;
        Assert.Contains(SampleProblemLibrary.Lessons, l => l.Code == problem.Lesson);
        Assert.True(problem.Rule is not null || problem.Member is not null || problem.Given is not null || problem.GivenRegex is not null || problem.Output is not null, id);
        if (problem.Output is not null) return; // Checked by the tape it leaves; see Unary_adder_leaves_the_sum.

        var dfa = problem.RegularDfa();
        foreach (var w in AnswerChecker.Strings(problem.Alphabet, 6))
        {
            var expected = problem.Rule is not null || problem.Member is not null ? problem.Contains(w) : dfa!.Accepts(w);
            if (dfa is not null) Assert.True(expected == dfa.Accepts(w), $"{id}: DFA on '{w}'");
            if (problem.Given is { } given && given().Kind is MachineKind.Dfa or MachineKind.Nfa)
            {
                Assert.True(expected == EpsilonNfa.FromAutomaton(given()).Accepts(w), $"{id}: given diagram on '{w}'");
            }
            if (problem.ModelAnswer is { } model && problem.Answer == AnswerKind.Regex)
            {
                Assert.True(expected == EpsilonNfa.FromRegex(RegexParser.Parse(model)).Accepts(w), $"{id}: model regex {model} on '{w}'");
            }
            if (problem.ModelAnswer is { } rules && problem.Answer is AnswerKind.Grammar or AnswerKind.Pda && w.Length <= 6)
            {
                Assert.True(expected == EarleyRecognizer.Accepts(ContextFreeGrammar.Parse(rules), w), $"{id}: model grammar on '{w}'");
            }
        }
    }

    [Theory]
    [MemberData(nameof(Ids))]
    public void Model_diagrams_pass_the_checker(string id)
    {
        var problem = SampleProblemLibrary.Find(id)!;
        if (problem.ModelDiagram() is not { } model) return;
        var result = problem.Check(model.ToJson());
        Assert.True(result.Correct, $"{id}: {result.Summary}");
    }

    [Theory]
    [InlineData("III+II", "IIIII")]
    [InlineData("+I", "I")]
    [InlineData("II+", "II")]
    [InlineData("+", "")]
    public void Unary_adder_leaves_the_sum(string input, string sum)
    {
        var model = SampleProblemLibrary.Find("tm-unary-add")!.ModelDiagram()!;
        Assert.Equal(sum, MachineEngines.For(model).Run(input).Path[^1].Tape.Trim('#'));
    }

    [Fact]
    public void Output_checker_rejects_a_machine_that_leaves_the_wrong_tape()
    {
        var problem = SampleProblemLibrary.Find("tm-unary-add")!;
        var lazy = problem.ModelDiagram()!;
        lazy.States.Single(s => s.Name == "join").Machine = "I";
        Assert.False(problem.Check(lazy.ToJson()).Correct);
    }

    [Fact]
    public void Checker_finds_the_shortest_counterexample()
    {
        var problem = SampleProblemLibrary.Find("re-aa-bb")!;
        var result = problem.Check("aa(a+b)*");
        Assert.False(result.Correct);
        Assert.Equal("aa", result.Mismatch!.Word);
        Assert.True(problem.Check("aa(a + b)*bb").Correct);
        Assert.NotNull(problem.Check("aa(a+").Error);
    }

    [Fact]
    public void Regular_grammar_answers_must_be_right_linear()
    {
        var problem = SampleProblemLibrary.Find("rg-not-baba")!;
        Assert.NotNull(problem.Check("S → SS | a").Error);
        Assert.True(problem.Check(RegularGrammar.FromDfa(problem.RegularDfa()!)).Correct);
    }

    [Theory]
    [InlineData("nfa-bbaa", "bbaa")]
    [InlineData("nfa-abba", "abba")]
    [InlineData("nfa-baab", "baab")]
    [InlineData("nfa-aab-or-bba", "bba")]
    public void Nfa_models_read_the_pattern_in_one_arrow(string id, string pattern)
    {
        var model = SampleProblemLibrary.Find(id)!.ModelDiagram()!;
        Assert.Contains(model.Transitions, t => t.Read == pattern);
    }

    [Fact]
    public void Nfa_model_for_a_negation_reads_one_symbol_per_arrow()
    {
        var model = SampleProblemLibrary.Find("nfa-not-aabb")!.ModelDiagram()!;
        Assert.All(model.Transitions, t => Assert.True(t.Read.Length <= 1));
    }
}
