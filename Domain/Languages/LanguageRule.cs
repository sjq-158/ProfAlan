using ProfAlan.Domain.Regular;

namespace ProfAlan.Domain.Languages;

public enum ConditionKind
{
    StartsWith,
    EndsWith,
    Contains,
    NotStartsWith,
    NotEndsWith,
    NotContains,
    AtLeast,
    AtMost,
    Exactly,
    EvenCount,
    OddCount,
    CountDivisibleBy,
    LengthAtLeast,
    LengthAtMost,
    LengthExactly,
    LengthEven,
    LengthOdd,
    LengthDivisibleBy
}

/// <summary>How two parts of a language definition are joined: union (+) or concatenation.</summary>
public enum LanguageJoin
{
    Union,
    Concat
}

/// <summary>
/// One property of w, such as "starts with aa" or "at least 2 occurrences of b". A condition with
/// several targets holds when any of them does ("starts with aa or bb").
/// </summary>
public sealed record Condition(ConditionKind Kind, IReadOnlyList<string> Targets, int Count = 0)
{
    public Condition(ConditionKind kind, string target, int count = 0) : this(kind, [target], count) { }

    public bool NeedsTarget => Kind is not (ConditionKind.LengthAtLeast or ConditionKind.LengthAtMost or ConditionKind.LengthExactly
        or ConditionKind.LengthEven or ConditionKind.LengthOdd or ConditionKind.LengthDivisibleBy);

    public bool NeedsCount => Kind is ConditionKind.AtLeast or ConditionKind.AtMost or ConditionKind.Exactly or ConditionKind.CountDivisibleBy
        or ConditionKind.LengthAtLeast or ConditionKind.LengthAtMost or ConditionKind.LengthExactly or ConditionKind.LengthDivisibleBy;

    public static string Label(ConditionKind kind) => kind switch
    {
        ConditionKind.StartsWith => "starts with",
        ConditionKind.EndsWith => "ends with",
        ConditionKind.Contains => "contains",
        ConditionKind.NotStartsWith => "does not start with",
        ConditionKind.NotEndsWith => "does not end with",
        ConditionKind.NotContains => "does not contain",
        ConditionKind.AtLeast => "has at least N occurrences of",
        ConditionKind.AtMost => "has at most N occurrences of",
        ConditionKind.Exactly => "has exactly N occurrences of",
        ConditionKind.EvenCount => "has an even number of",
        ConditionKind.OddCount => "has an odd number of",
        ConditionKind.CountDivisibleBy => "has a number of … divisible by N",
        ConditionKind.LengthAtLeast => "|w| ≥ N",
        ConditionKind.LengthAtMost => "|w| ≤ N",
        ConditionKind.LengthExactly => "|w| = N",
        ConditionKind.LengthEven => "|w| is even",
        ConditionKind.LengthOdd => "|w| is odd",
        _ => "|w| is divisible by N"
    };

    public string Describe()
    {
        var targets = string.Join(" or ", Targets);
        return Kind switch
        {
            ConditionKind.AtLeast => $"has at least {Count} {Occurrences(targets)}",
            ConditionKind.AtMost => $"has at most {Count} {Occurrences(targets)}",
            ConditionKind.Exactly => $"has exactly {Count} {Occurrences(targets)}",
            ConditionKind.EvenCount => $"has an even number of {targets}",
            ConditionKind.OddCount => $"has an odd number of {targets}",
            ConditionKind.CountDivisibleBy => $"the number of {targets} is divisible by {Count}",
            ConditionKind.LengthAtLeast => $"|w| ≥ {Count}",
            ConditionKind.LengthAtMost => $"|w| ≤ {Count}",
            ConditionKind.LengthExactly => $"|w| = {Count}",
            ConditionKind.LengthEven => "|w| is even",
            ConditionKind.LengthOdd => "|w| is odd",
            ConditionKind.LengthDivisibleBy => $"|w| is divisible by {Count}",
            _ => $"{Label(Kind)} {targets}"
        };

        static string Occurrences(string t) => $"occurrences of {t}";
    }

    /// <summary>The definition itself, checked directly on w. The automata are tested against this.</summary>
    public bool Holds(string w)
    {
        if (!NeedsTarget) return HoldsFor(w, "");
        return Targets.Any(t => HoldsFor(w, t));
    }

    private bool HoldsFor(string w, string t) => Kind switch
    {
        ConditionKind.StartsWith => w.StartsWith(t, StringComparison.Ordinal),
        ConditionKind.EndsWith => w.EndsWith(t, StringComparison.Ordinal),
        ConditionKind.Contains => w.Contains(t, StringComparison.Ordinal),
        ConditionKind.NotStartsWith => !w.StartsWith(t, StringComparison.Ordinal),
        ConditionKind.NotEndsWith => !w.EndsWith(t, StringComparison.Ordinal),
        ConditionKind.NotContains => !w.Contains(t, StringComparison.Ordinal),
        ConditionKind.AtLeast => Occurrences(w, t) >= Count,
        ConditionKind.AtMost => Occurrences(w, t) <= Count,
        ConditionKind.Exactly => Occurrences(w, t) == Count,
        ConditionKind.EvenCount => Occurrences(w, t) % 2 == 0,
        ConditionKind.OddCount => Occurrences(w, t) % 2 == 1,
        ConditionKind.CountDivisibleBy => Occurrences(w, t) % Count == 0,
        ConditionKind.LengthAtLeast => w.Length >= Count,
        ConditionKind.LengthAtMost => w.Length <= Count,
        ConditionKind.LengthExactly => w.Length == Count,
        ConditionKind.LengthEven => w.Length % 2 == 0,
        ConditionKind.LengthOdd => w.Length % 2 == 1,
        _ => w.Length % Count == 0
    };

    /// <summary>Occurrences of t in w, overlapping ones included (aaa has two occurrences of aa).</summary>
    public static int Occurrences(string w, string t)
    {
        var n = 0;
        for (var i = 0; i + t.Length <= w.Length; i++)
        {
            if (string.CompareOrdinal(w, i, t, 0, t.Length) == 0) n++;
        }
        return n;
    }

    public string? Problem(string alphabet)
    {
        if (NeedsCount && (Count < 0 || Count > 12)) return "Use a number N from 0 to 12.";
        if (Kind is ConditionKind.CountDivisibleBy or ConditionKind.LengthDivisibleBy && Count < 1) return "Divisible by needs N ≥ 1.";
        if (!NeedsTarget) return null;
        if (Targets.Count == 0 || Targets.Any(t => t.Length == 0)) return "Type a string for every condition.";
        if (Targets.Any(t => t.Length > 6)) return "Keep each string to at most 6 symbols.";
        var bad = Targets.SelectMany(t => t).Where(c => !alphabet.Contains(c)).Distinct().ToList();
        return bad.Count > 0 ? $"{string.Join(", ", bad)} is not in Σ = {{{string.Join(", ", alphabet.ToCharArray())}}}." : null;
    }
}

/// <summary>Conditions that must all hold (AND).</summary>
public sealed record ConditionGroup(IReadOnlyList<Condition> Conditions)
{
    public bool Holds(string w) => Conditions.All(c => c.Holds(w));

    public string Describe() => string.Join(" and ", Conditions.Select(c => c.Describe()));
}

/// <summary>
/// A language over Σ defined by groups of conditions, joined by union (+) or concatenation.
/// Concatenation binds tighter than union, as in regular expressions: G₁ · G₂ + G₃ is (G₁G₂) + G₃.
/// </summary>
public sealed record LanguageRule(IReadOnlyList<ConditionGroup> Groups, IReadOnlyList<LanguageJoin> Joins, string Alphabet = "ab")
{
    public LanguageRule(params ConditionGroup[] groups) : this(groups, groups.Skip(1).Select(_ => LanguageJoin.Union).ToList()) { }

    public static LanguageRule Single(params Condition[] conditions) => new(new ConditionGroup(conditions));

    /// <summary>The groups split into terms at each +, so each term is a concatenation of groups.</summary>
    public IReadOnlyList<IReadOnlyList<ConditionGroup>> Terms()
    {
        var terms = new List<IReadOnlyList<ConditionGroup>>();
        var current = new List<ConditionGroup>();
        for (var i = 0; i < Groups.Count; i++)
        {
            if (i > 0 && Joins[i - 1] == LanguageJoin.Union)
            {
                terms.Add(current);
                current = [];
            }
            current.Add(Groups[i]);
        }
        if (current.Count > 0) terms.Add(current);
        return terms;
    }

    public string Describe()
    {
        var terms = Terms().Select(term => term.Count == 1
            ? term[0].Describe()
            : string.Join(" · ", term.Select(g => $"({g.Describe()})")));
        return string.Join(" + ", Terms().Count > 1 ? terms.Select(t => t.Contains(" · ") ? t : $"({t})") : terms);
    }

    public string SetNotation => Terms().Any(t => t.Count > 1)
        ? $"L = {Describe()}"
        : $"L = {{ w ∈ {{{string.Join(",", Alphabet.ToCharArray())}}}* | w {Describe()} }}";

    /// <summary>Membership straight from the definition: some term splits w into pieces that satisfy its groups in order.</summary>
    public bool Contains(string w) => Terms().Any(term => Splits(w, term, 0));

    private static bool Splits(string w, IReadOnlyList<ConditionGroup> groups, int index)
    {
        if (index == groups.Count - 1) return groups[index].Holds(w);
        for (var cut = 0; cut <= w.Length; cut++)
        {
            if (groups[index].Holds(w[..cut]) && Splits(w[cut..], groups, index + 1)) return true;
        }
        return false;
    }

    public string? Problem()
    {
        if (Alphabet.Length == 0) return "Σ needs at least one symbol.";
        if (Groups.Count == 0 || Groups.Any(g => g.Conditions.Count == 0)) return "Every group needs at least one condition.";
        if (Joins.Count != Groups.Count - 1) return "Join every pair of groups with + or concatenation.";
        return Groups.SelectMany(g => g.Conditions).Select(c => c.Problem(Alphabet)).FirstOrDefault(p => p is not null);
    }

    /// <summary>The minimal DFA for the language.</summary>
    public Dfa ToDfa()
    {
        Dfa? result = null;
        foreach (var term in Terms())
        {
            Dfa? product = null;
            foreach (var group in term)
            {
                var dfa = group.Conditions.Select(c => RuleCompiler.Compile(c, Alphabet)).Aggregate((x, y) => x.Intersect(y)).Minimize();
                product = product is null ? dfa : product.Concat(dfa);
            }
            result = result is null ? product! : result.Union(product!).Minimize();
        }
        return result!.Minimize();
    }
}
