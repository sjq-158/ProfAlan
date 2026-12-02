using ProfAlan.Domain.Regular;

namespace ProfAlan.Domain.Languages;

/// <summary>Builds a DFA for one condition. Substring conditions follow the pattern with the KMP fall-back.</summary>
public static class RuleCompiler
{
    public static Dfa Compile(Condition condition, string alphabet)
    {
        if (!condition.NeedsTarget) return Length(condition, alphabet);
        return condition.Targets.Select(t => Single(condition, t, alphabet)).Aggregate((x, y) => x.Union(y)).Minimize();
    }

    private static Dfa Single(Condition condition, string t, string alphabet) => condition.Kind switch
    {
        ConditionKind.StartsWith => StartsWith(t, alphabet),
        ConditionKind.NotStartsWith => StartsWith(t, alphabet).Complement(),
        ConditionKind.EndsWith => Matcher(t, alphabet, sticky: false),
        ConditionKind.NotEndsWith => Matcher(t, alphabet, sticky: false).Complement(),
        ConditionKind.Contains => Matcher(t, alphabet, sticky: true),
        ConditionKind.NotContains => Matcher(t, alphabet, sticky: true).Complement(),
        _ => Counter(condition, t, alphabet)
    };

    /// <summary>State i: the first i symbols of t matched; -1 is the dead state.</summary>
    private static Dfa StartsWith(string t, string alphabet) =>
        Dfa.FromFunction(alphabet, 0, (i, c) => i == t.Length ? i : i >= 0 && t[i] == c ? i + 1 : -1, i => i == t.Length);

    /// <summary>State j: the longest suffix of what was read that is a prefix of t. Contains stays in j = |t| once reached.</summary>
    private static Dfa Matcher(string t, string alphabet, bool sticky) =>
        Dfa.FromFunction(alphabet, 0, (j, c) => sticky && j == t.Length ? j : Advance(t, j, c), j => j == t.Length);

    /// <summary>Counts occurrences of t (overlapping), capped or taken modulo as the condition needs.</summary>
    private static Dfa Counter(Condition condition, string t, string alphabet)
    {
        var n = condition.Count;
        int Bump(int count) => condition.Kind switch
        {
            ConditionKind.AtLeast => Math.Min(count + 1, n),
            ConditionKind.AtMost or ConditionKind.Exactly => Math.Min(count + 1, n + 1),
            ConditionKind.EvenCount or ConditionKind.OddCount => (count + 1) % 2,
            _ => (count + 1) % n
        };
        bool Accept(int count) => condition.Kind switch
        {
            ConditionKind.AtLeast => count >= n,
            ConditionKind.AtMost => count <= n,
            ConditionKind.Exactly => count == n,
            ConditionKind.EvenCount => count == 0,
            ConditionKind.OddCount => count == 1,
            _ => count == 0
        };

        return Dfa.FromFunction(alphabet, (Match: 0, Count: 0), (state, c) =>
        {
            var j = Advance(t, state.Match, c);
            return (j, j == t.Length ? Bump(state.Count) : state.Count);
        }, state => Accept(state.Count));
    }

    private static Dfa Length(Condition condition, string alphabet)
    {
        var n = condition.Count;
        return condition.Kind switch
        {
            ConditionKind.LengthEven => Dfa.FromFunction(alphabet, 0, (k, _) => 1 - k, k => k == 0),
            ConditionKind.LengthOdd => Dfa.FromFunction(alphabet, 0, (k, _) => 1 - k, k => k == 1),
            ConditionKind.LengthDivisibleBy => Dfa.FromFunction(alphabet, 0, (k, _) => (k + 1) % n, k => k == 0),
            ConditionKind.LengthAtLeast => Dfa.FromFunction(alphabet, 0, (k, _) => Math.Min(k + 1, n), k => k >= n),
            ConditionKind.LengthAtMost => Dfa.FromFunction(alphabet, 0, (k, _) => Math.Min(k + 1, n + 1), k => k <= n),
            _ => Dfa.FromFunction(alphabet, 0, (k, _) => Math.Min(k + 1, n + 1), k => k == n)
        };
    }

    /// <summary>After matching j symbols of t and reading c, how many are matched now (falling back after a full match).</summary>
    public static int Advance(string t, int j, char c)
    {
        var read = t[..j] + c;
        for (var length = Math.Min(t.Length, read.Length); length > 0; length--)
        {
            if (read.EndsWith(t[..length], StringComparison.Ordinal)) return length;
        }
        return 0;
    }
}
