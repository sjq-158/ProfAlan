using ProfAlan.Domain.Languages;

namespace ProfAlan.Tests;

public class LanguageParserTests
{
    public static TheoryData<string, Func<string, bool>> Definitions() => new()
    {
        { "starts with aa and ends with bb", w => w.StartsWith("aa") && w.EndsWith("bb") },
        { "w contains aa or bb as a substring", w => w.Contains("aa") || w.Contains("bb") },
        { "contains both bba and abb", w => w.Contains("bba") && w.Contains("abb") },
        { "L = { w ∈ {a,b}* | w does not contain aba }", w => !w.Contains("aba") },
        { "|w| <= 3", w => w.Length <= 3 },
        { "|w| > 3", w => w.Length > 3 },
        { "|w| is divisible by 3", w => w.Length % 3 == 0 },
        { "the number of b's is divisible by 3", w => w.Count(c => c == 'b') % 3 == 0 },
        { "at least 4 a's", w => w.Count(c => c == 'a') >= 4 },
        { "has an odd number of b", w => w.Count(c => c == 'b') % 2 == 1 },
        { "starts with bab or ends with aba", w => w.StartsWith("bab") || w.EndsWith("aba") },
        { "(starts with bab) + (ends with aba)", w => w.StartsWith("bab") || w.EndsWith("aba") },
        { "starts with aa and ends with bb and |w| is odd", w => w.StartsWith("aa") && w.EndsWith("bb") && w.Length % 2 == 1 },
        { "(starts with a)(|w| is even)", w => Enumerable.Range(0, w.Length + 1).Any(i => w[..i].StartsWith('a') && (w.Length - i) % 2 == 0) },
        { "aa(a + b)*bb", w => w.Length >= 4 && w.StartsWith("aa") && w.EndsWith("bb") }
    };

    [Theory]
    [MemberData(nameof(Definitions))]
    public void Reads_class_phrases_and_regular_expressions(string text, Func<string, bool> member)
    {
        var parsed = LanguageParser.Parse(text, "ab");
        Assert.True(parsed.IsValid, parsed.Error);
        var dfa = parsed.ToDfa("ab")!;
        foreach (var w in LanguageRuleTests.AllStrings(6))
        {
            Assert.True(member(w) == dfa.Accepts(w), $"{text} on '{w}'");
        }
    }

    [Theory]
    [InlineData("starts with")]
    [InlineData("contains a b c")]
    [InlineData("contains c")]
    [InlineData("(starts with a")]
    [InlineData("aa(a+")]
    public void Explains_what_it_could_not_read(string text) =>
        Assert.NotNull(LanguageParser.Parse(text, "ab").Error);
}
