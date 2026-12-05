using ProfAlan.Domain.Automata;
using ProfAlan.Domain.Languages;
using ProfAlan.Domain.Problems;

namespace ProfAlan.Tests;

public class RuleNfaTests
{
    [Theory]
    [MemberData(nameof(LanguageParserTests.Definitions), MemberType = typeof(LanguageParserTests))]
    public void Accepts_the_same_strings_as_the_definition(string text, Func<string, bool> member)
    {
        var parsed = LanguageParser.Parse(text, "ab");
        if (parsed.Rule is null) return;
        var nfa = RuleNfa.Build(parsed.Rule);
        var engine = MachineEngines.For(nfa);
        Assert.Equal(MachineKind.Nfa, nfa.Kind);
        foreach (var w in AnswerChecker.Strings("ab", 7))
        {
            Assert.True(member(w) == (engine.Run(w).Verdict == Verdict.Accepted), $"{text}: {w}");
        }
    }

    [Fact]
    public void Reads_whole_strings_on_its_arrows()
    {
        var nfa = RuleNfa.Build(LanguageParser.Parse("starts with aa and ends with bb", "ab").Rule!);
        Assert.Equal(3, nfa.States.Count);
        Assert.Contains(nfa.Transitions, t => t.Read == "aa");
        Assert.Contains(nfa.Transitions, t => t.Read == "bb");
    }

    [Fact]
    public void Keeps_strings_where_the_prefix_and_suffix_overlap()
    {
        var engine = MachineEngines.For(RuleNfa.Build(LanguageParser.Parse("starts with ab and ends with ba", "ab").Rule!));
        Assert.Equal(Verdict.Accepted, engine.Run("aba").Verdict);
        Assert.Equal(Verdict.Rejected, engine.Run("ab").Verdict);
    }

    [Theory]
    [InlineData("does not contain aba")]
    [InlineData("does not start with ab")]
    [InlineData("does not end with ba")]
    [InlineData("does not start with a and does not end with bb")]
    public void Negated_conditions_read_symbols_without_e_arrows(string text)
    {
        var nfa = RuleNfa.Build(LanguageParser.Parse(text, "ab").Rule!);
        Assert.DoesNotContain(nfa.Transitions, t => t.Read.Length == 0);
    }
}
