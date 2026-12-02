using ProfAlan.Domain.Grammars;
using ProfAlan.Domain.Languages;
using ProfAlan.Domain.Regular;

namespace ProfAlan.Tests;

public class LanguageRuleTests
{
    public static IEnumerable<string> AllStrings(int maxLength, string alphabet = "ab")
    {
        var layer = new List<string> { "" };
        for (var n = 0; n <= maxLength; n++)
        {
            foreach (var w in layer) yield return w;
            layer = layer.SelectMany(w => alphabet.Select(c => w + c)).ToList();
        }
    }

    public static TheoryData<string, LanguageRule> Rules() => new()
    {
        { "starts with aa and ends with bb", LanguageRule.Single(new Condition(ConditionKind.StartsWith, "aa"), new Condition(ConditionKind.EndsWith, "bb")) },
        { "contains aa or bb", LanguageRule.Single(new Condition(ConditionKind.Contains, ["aa", "bb"])) },
        { "contains aa and bb", LanguageRule.Single(new Condition(ConditionKind.Contains, "aa"), new Condition(ConditionKind.Contains, "bb")) },
        { "|w| ≤ 3", LanguageRule.Single(new Condition(ConditionKind.LengthAtMost, [], 3)) },
        { "|w| > 3", LanguageRule.Single(new Condition(ConditionKind.LengthAtLeast, [], 4)) },
        { "number of b divisible by 3", LanguageRule.Single(new Condition(ConditionKind.CountDivisibleBy, "b", 3)) },
        { "starts with aa, ends with bb, |w| odd", LanguageRule.Single(new Condition(ConditionKind.StartsWith, "aa"), new Condition(ConditionKind.EndsWith, "bb"), new Condition(ConditionKind.LengthOdd, [])) },
        { "does not start with bbb", LanguageRule.Single(new Condition(ConditionKind.NotStartsWith, "bbb")) },
        { "at least 4 a", LanguageRule.Single(new Condition(ConditionKind.AtLeast, "a", 4)) },
        { "exactly 2 aa (overlapping)", LanguageRule.Single(new Condition(ConditionKind.Exactly, "aa", 2)) },
        { "starts with bab or ends with aba (two groups)", new LanguageRule(
            new ConditionGroup([new(ConditionKind.StartsWith, "bab")]),
            new ConditionGroup([new(ConditionKind.EndsWith, "aba")])) },
        { "concatenation: (starts with a)(|w| even)", new LanguageRule(
            [new ConditionGroup([new(ConditionKind.StartsWith, "a")]), new ConditionGroup([new Condition(ConditionKind.LengthEven, [])])],
            [LanguageJoin.Concat]) },
        { "concatenation then union", new LanguageRule(
            [new ConditionGroup([new(ConditionKind.Exactly, "b", 1)]), new ConditionGroup([new(ConditionKind.EndsWith, "a")]), new ConditionGroup([new Condition(ConditionKind.LengthExactly, [], 0)])],
            [LanguageJoin.Concat, LanguageJoin.Union]) }
    };

    [Theory]
    [MemberData(nameof(Rules))]
    public void Every_form_matches_the_definition(string name, LanguageRule rule)
    {
        Assert.Null(rule.Problem());
        var dfa = rule.ToDfa();
        var regex = EpsilonNfa.FromRegex(StateElimination.FromDfa(dfa.ToAutomaton()));
        var grammar = ContextFreeGrammar.Parse(RegularGrammar.FromDfa(dfa));
        Assert.Null(RegularGrammar.FirstNonRegularRule(grammar));
        var tm = MachineEngines.For(DfaConversions.ToTuringMachine(dfa));
        var pda = MachineEngines.For(DfaConversions.ToPda(dfa));
        Assert.DoesNotContain(tm.Validate(), i => i.Severity == IssueSeverity.Error);

        foreach (var w in AllStrings(7))
        {
            var expected = rule.Contains(w);
            Assert.True(expected == dfa.Accepts(w), $"{name}: DFA on '{w}'");
            Assert.True(expected == regex.Accepts(w), $"{name}: regex on '{w}'");
            if (w.Length > 6) continue;
            Assert.True(expected == EarleyRecognizer.Accepts(grammar, w), $"{name}: grammar on '{w}'");
            Assert.True(expected == (tm.Run(w).Verdict == Verdict.Accepted), $"{name}: TM on '{w}'");
            Assert.True(expected == pda.Run(w).Accepted, $"{name}: PDA on '{w}'");
        }
    }

    [Theory]
    [InlineData(ConditionKind.Contains, "aaa", 4)]
    [InlineData(ConditionKind.StartsWith, "aaa", 5)]
    [InlineData(ConditionKind.EndsWith, "aba", 4)]
    public void Minimal_dfa_has_the_textbook_number_of_states(ConditionKind kind, string pattern, int states) =>
        Assert.Equal(states, LanguageRule.Single(new Condition(kind, pattern)).ToDfa().StateCount);

    [Fact]
    public void Subset_construction_and_closure_constructions_keep_the_language()
    {
        var first = LanguageRule.Single(new Condition(ConditionKind.StartsWith, "ab")).ToDfa();
        var second = LanguageRule.Single(new Condition(ConditionKind.OddCount, "b")).ToDfa();
        var union = EpsilonNfa.FromAutomaton(Construction.Union(first.ToAutomaton(), second.ToAutomaton()));
        var concat = EpsilonNfa.FromAutomaton(Construction.Concat(first.ToAutomaton(), second.ToAutomaton()));
        var star = Dfa.Determinize(EpsilonNfa.FromAutomaton(Construction.Star(first.ToAutomaton())), "ab").Dfa;

        foreach (var w in AllStrings(7))
        {
            Assert.Equal(first.Accepts(w) || second.Accepts(w), union.Accepts(w));
            Assert.Equal(first.Accepts(w) && second.Accepts(w), first.Intersect(second).Accepts(w));
            Assert.Equal(!first.Accepts(w), first.Complement().Accepts(w));
            Assert.Equal(Enumerable.Range(0, w.Length + 1).Any(i => first.Accepts(w[..i]) && second.Accepts(w[i..])), concat.Accepts(w));
            Assert.Equal(w.Length == 0 || StarMember(w), star.Accepts(w));
        }

        bool StarMember(string w) => w.Length == 0 || Enumerable.Range(1, w.Length).Any(i => first.Accepts(w[..i]) && StarMember(w[i..]));
    }
}
