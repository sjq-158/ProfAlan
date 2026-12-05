using ProfAlan.Domain.Automata;
using ProfAlan.Domain.Languages;
using ProfAlan.Domain.Problems;
using ProfAlan.Domain.Regular;

namespace ProfAlan.Tests;

public class ClassNotesTests
{
    private static readonly IReadOnlyList<string> Strings = AnswerChecker.Strings("ab", 8).ToList();

    private static void SameLanguage(Func<string, bool> expected, Func<string, bool> actual, string what)
    {
        foreach (var w in Strings) Assert.True(expected(w) == actual(w), $"{what}: \"{w}\"");
    }

    private static Automaton Machine(MachineKind kind, string start, string[] finals, params (string From, string Read, string To)[] arrows)
    {
        var m = new Automaton { Kind = kind, Alphabet = ['a', 'b'] };
        foreach (var name in arrows.SelectMany(a => new[] { a.From, a.To }).Prepend(start).Distinct())
        {
            m.States.Add(new StateNode { Name = name, IsInitial = name == start, IsFinal = finals.Contains(name) });
        }
        foreach (var (from, read, to) in arrows) m.Transitions.Add(new TransitionRule { From = from, Read = read, To = to });
        return m;
    }

    [Theory]
    [InlineData("aa(a + b)*bb", "starts with aa and ends with bb")]
    [InlineData("(a + b)*(aa + bb)(a + b)*", "contains aa or bb")]
    [InlineData("(a + b)*aa(a + b)*bb(a + b)* + (a + b)*bb(a + b)*aa(a + b)*", "contains aa and contains bb")]
    [InlineData("(∅* + a + b)(∅* + a + b)(∅* + a + b)", "|w| <= 3")]
    [InlineData("(a + b)(a + b)(a + b)(a + b)(a + b)*", "|w| > 3")]
    public void Language_to_regex_matches_the_definition(string regex, string definition)
    {
        var rule = LanguageParser.Parse(definition, "ab");
        Assert.True(rule.IsValid, rule.Error);
        var dfa = rule.ToDfa("ab")!;
        SameLanguage(dfa.Accepts, Dfa.FromRegex(regex, "ab").Accepts, regex);
    }

    [Theory]
    [InlineData("starts with aab", 5)]
    [InlineData("contains bba", 4)]
    [InlineData("ends with aab", 4)]
    [InlineData("|w| is divisible by 3", 3)]
    [InlineData("does not contain aaa", 4)]
    public void Language_to_DFA_has_as_many_states_as_in_the_notes(string definition, int states)
    {
        var dfa = LanguageParser.Parse(definition, "ab").ToDfa("ab")!.Minimize();
        Assert.Equal(states, dfa.StateCount);
    }

    [Theory]
    [InlineData("contains bbaa", "bbaa")]
    [InlineData("starts with abba", "abba")]
    [InlineData("ends with baab", "baab")]
    public void Language_to_NFA_reads_the_whole_string_on_one_arrow(string definition, string label)
    {
        var nfa = RuleNfa.Build(LanguageParser.Parse(definition, "ab").Rule!);
        Assert.Equal(2, nfa.States.Count);
        Assert.Single(nfa.Transitions, t => t.Read == label);
    }

    [Theory]
    [InlineData("(a + b)*a", 2, "a")]
    [InlineData("aa(a + b)*bb", 3, "aa,bb")]
    [InlineData("(a + b)*(aa + bb)(a + b)*", 2, "aa,bb")]
    [InlineData("bbb(aba + bab)*aaa", 3, "bbb,aba,bab,aaa")]
    public void Regex_to_NFA_reads_strings_without_e_arrows(string regex, int states, string labels)
    {
        var nfa = EpsilonNfa.FromRegex(RegexParser.Parse(regex)).ToStringNfa("ab");
        Assert.Equal(states, nfa.States.Count);
        Assert.DoesNotContain(nfa.Transitions, t => t.Read.Length == 0);
        foreach (var label in labels.Split(',')) Assert.Contains(nfa.Transitions, t => t.Read == label);
        var engine = MachineEngines.For(nfa);
        SameLanguage(Dfa.FromRegex(regex, "ab").Accepts, w => engine.Run(w).Verdict == Verdict.Accepted, regex);
    }

    [Theory]
    [InlineData("(a + b)*ab(a + b)* + b*")]
    [InlineData("(ab*)*")]
    [InlineData("a*b*a*")]
    [InlineData("(∅* + a + b)(∅* + a + b)")]
    [InlineData("(aa + b)*(a + bb)")]
    public void Regex_to_string_NFA_keeps_the_language(string regex)
    {
        var nfa = EpsilonNfa.FromRegex(RegexParser.Parse(regex)).ToStringNfa("ab");
        Assert.DoesNotContain(nfa.Transitions, t => t.Read.Length == 0);
        var engine = MachineEngines.For(nfa);
        SameLanguage(Dfa.FromRegex(regex, "ab").Accepts, w => engine.Run(w).Verdict == Verdict.Accepted, regex);
    }

    [Fact]
    public void Starts_with_bab_or_ends_with_aba_branches_on_e_arrows()
    {
        var nfa = RuleNfa.Build(LanguageParser.Parse("starts with bab or ends with aba", "ab").Rule!);
        Assert.Equal(2, nfa.Transitions.Count(t => t.Read.Length == 0));
        var engine = MachineEngines.For(nfa);
        SameLanguage(w => w.StartsWith("bab") || w.EndsWith("aba"), w => engine.Run(w).Verdict == Verdict.Accepted, "bab/aba");
    }

    [Fact]
    public void Does_not_contain_aabb_has_no_dead_state_in_the_NFA()
    {
        var nfa = RuleNfa.Build(LanguageParser.Parse("does not contain aabb", "ab").Rule!);
        Assert.Equal(4, nfa.States.Count);
        Assert.All(nfa.States, s => Assert.True(s.IsFinal));
        var engine = MachineEngines.For(nfa);
        SameLanguage(w => !w.Contains("aabb"), w => engine.Run(w).Verdict == Verdict.Accepted, "not aabb");
    }

    [Fact]
    public void NFA_to_DFA_first_example_gives_s0_to_s3()
    {
        var nfa = Machine(MachineKind.Nfa, "q0", ["q2"], ("q0", "a", "q0"), ("q0", "b", "q0"), ("q0", "b", "q1"), ("q1", "b", "q2"), ("q2", "a", "q2"), ("q2", "b", "q2"));
        var (dfa, subsets) = Dfa.Determinize(EpsilonNfa.FromAutomaton(nfa), "ab");
        Assert.Equal(4, dfa.StateCount);
        Assert.Equal(2, dfa.Accepting.Count);
        SameLanguage(w => w.Contains("bb"), dfa.Accepts, "contains bb");
    }

    [Fact]
    public void NFA_to_DFA_second_example_gives_s0_to_s2()
    {
        var nfa = Machine(MachineKind.Nfa, "q0", ["q2"], ("q0", "a", "q0"), ("q0", "b", "q0"), ("q0", "b", "q1"), ("q1", "b", "q2"));
        var (dfa, _) = Dfa.Determinize(EpsilonNfa.FromAutomaton(nfa), "ab");
        Assert.Equal(3, dfa.StateCount);
        SameLanguage(w => w.EndsWith("bb"), dfa.Accepts, "ends with bb");
    }

    [Fact]
    public void NFA_with_e_to_DFA_has_a_dead_state_for_a_after_b()
    {
        var nfa = Machine(MachineKind.Nfa, "q0", ["q0", "q1"], ("q0", "a", "q0"), ("q0", "", "q1"), ("q1", "b", "q1"));
        var (dfa, subsets) = Dfa.Determinize(EpsilonNfa.FromAutomaton(nfa), "ab");
        Assert.Equal(3, dfa.StateCount);
        Assert.Contains(subsets, s => s.Count == 0);
        SameLanguage(w => System.Text.RegularExpressions.Regex.IsMatch(w, "^a*b*$"), dfa.Accepts, "a*b*");
    }

    [Theory]
    [InlineData("starts with abb", "abb(a + b)*")]
    [InlineData("contains abb", "b*aa*b(aa*b)*b(a + b)*")]
    [InlineData("ends with abb", "b*aa*b(aa*b)*b(bb*aa*b(aa*b)*b + aa*b(aa*b)*b)*")]
    public void DFA_to_regex_by_state_elimination_matches_the_notes(string definition, string notes)
    {
        var dfa = LanguageParser.Parse(definition, "ab").ToDfa("ab")!.Minimize();
        var regex = StateElimination.FromDfa(dfa.ToAutomaton()).ToString();
        SameLanguage(Dfa.FromRegex(notes, "ab").Accepts, Dfa.FromRegex(regex, "ab").Accepts, regex);
        SameLanguage(dfa.Accepts, Dfa.FromRegex(regex, "ab").Accepts, definition);
    }

    [Fact]
    public void Regex_to_NFA_by_Thompson_accepts_the_language()
    {
        var nfa = EpsilonNfa.FromRegex(RegexParser.Parse("bbb(aba + bab)*aaa"));
        foreach (var w in new[] { "bbbaaa", "bbbabaaaa", "bbbbabaaa", "bbbabababaaa" }) Assert.True(nfa.Accepts(w), w);
        foreach (var w in new[] { "", "bbaaa", "bbbaa", "bbbabaaa", "bbbaaab" }) Assert.False(nfa.Accepts(w), w);
    }

    [Fact]
    public void Empty_string_edge_cases_follow_the_definitions()
    {
        Assert.True(LanguageParser.Parse("|w| <= 3", "ab").ToDfa("ab")!.Accepts(""));
        Assert.True(LanguageParser.Parse("does not contain aaa", "ab").ToDfa("ab")!.Accepts(""));
        Assert.True(LanguageParser.Parse("|w| is divisible by 3", "ab").ToDfa("ab")!.Accepts(""));
        Assert.False(LanguageParser.Parse("starts with aab", "ab").ToDfa("ab")!.Accepts(""));
        Assert.True(LanguageParser.Parse("has an even number of b", "ab").ToDfa("ab")!.Accepts(""));
    }

    [Fact]
    public void Every_sample_problem_model_answer_is_marked_correct()
    {
        foreach (var problem in SampleProblemLibrary.All.Where(p => p.Answer is AnswerKind.Dfa or AnswerKind.Nfa or AnswerKind.Turing && p.Output is null))
        {
            if (problem.ModelDiagram() is not { } model) continue;
            Assert.True(problem.Check(model.ToJson()).Correct, problem.Id);
        }
    }

    [Fact]
    public void Turing_model_answers_leave_only_y_or_n_on_the_tape()
    {
        foreach (var problem in SampleProblemLibrary.All.Where(p => p.Answer is AnswerKind.Turing && p.Output is null))
        {
            if (problem.ModelDiagram() is not { IsMachineSchema: true } model) continue;
            foreach (var w in new[] { "", "a", "b", "ab", "ba", "aab", "abb", "aabb", "abab", "bbaa" })
            {
                var run = MachineEngines.For(model).Run(w);
                if (run.Verdict is Verdict.DidNotHalt) continue;
                Assert.True((problem.Contains(w) ? "Y" : "N") == run.Path[^1].Tape.Trim('#'), $"{problem.Id} on '{w}' left {run.Path[^1].Tape}");
            }
        }
    }
}
