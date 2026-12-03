using System.Text.RegularExpressions;
using ProfAlan.Domain.Regular;

namespace ProfAlan.Domain.Languages;

/// <summary>A typed language definition, read either as conditions on w or as a regular expression.</summary>
public sealed record ParsedLanguage(LanguageRule? Rule, string? Regex, string? Error)
{
    public bool IsValid => Error is null && (Rule is not null || Regex is not null);

    public Dfa? ToDfa(string alphabet) =>
        Rule?.ToDfa() ?? (Regex is { } r ? Dfa.FromRegex(r, alphabet) : null);
}

/// <summary>
/// Reads a language the way it is written in class, for example "starts with aa and ends with bb",
/// "contains aa or bb", "|w| is divisible by 3", "(starts with a)(|w| is even)" for a concatenation,
/// or "(starts with bab) + (ends with aba)" for a union. Anything without such phrases is read as a
/// regular expression, such as aa(a + b)*bb.
/// </summary>
public static partial class LanguageParser
{
    private static readonly string[] Phrases =
    [
        "starts with", "begins with", "ends with", "ends in", "contains", "does not", "doesn't", "has", "at least", "at most",
        "exactly", "even number", "odd number", "an even", "an odd", "number of", "the number", "|w|", "length"
    ];

    public static ParsedLanguage Parse(string text, string alphabet)
    {
        var source = SetBuilder().Match(text.Trim()) is { Success: true } set ? set.Groups["body"].Value.Trim() : text.Trim();
        if (source.Length == 0) return new ParsedLanguage(null, null, "Type a language, such as: starts with aa and ends with bb.");

        if (!LooksLikeConditions(source))
        {
            return RegexParser.TryParse(source, out _, out var regexError)
                ? new ParsedLanguage(null, source, null)
                : new ParsedLanguage(null, null, $"Not a condition or a regular expression: {regexError}");
        }

        try
        {
            var groups = new List<ConditionGroup>();
            var joins = new List<LanguageJoin>();
            // "starts with bab or ends with aba": an "or" before a new phrase is a union, like +.
            var terms = SplitTopLevel(source, '+')
                .SelectMany(t => t.TrimStart().StartsWith('(') ? [t] : SplitBeforePhrase(t, " or "));
            foreach (var term in terms)
            {
                var parts = Pieces(term.Trim());
                for (var i = 0; i < parts.Count; i++)
                {
                    if (groups.Count > 0) joins.Add(i == 0 ? LanguageJoin.Union : LanguageJoin.Concat);
                    groups.Add(parts[i]);
                }
            }
            var rule = new LanguageRule(groups, joins, alphabet);
            return rule.Problem() is { } problem ? new ParsedLanguage(null, null, problem) : new ParsedLanguage(rule, null, null);
        }
        catch (FormatException ex)
        {
            return new ParsedLanguage(null, null, ex.Message);
        }
    }

    private static bool LooksLikeConditions(string text)
    {
        var lower = text.ToLowerInvariant();
        return Phrases.Any(lower.Contains);
    }

    /// <summary>One union term: "(g1)(g2)" or "(g1) · (g2)" is a concatenation of groups, anything else a single group.</summary>
    private static List<ConditionGroup> Pieces(string term)
    {
        if (term.StartsWith('('))
        {
            var groups = new List<ConditionGroup>();
            var depth = 0;
            var start = -1;
            for (var i = 0; i < term.Length; i++)
            {
                if (term[i] == '(' && depth++ == 0) start = i + 1;
                else if (term[i] == ')' && --depth == 0)
                {
                    groups.AddRange(Pieces(term[start..i].Trim()));
                    start = -1;
                }
                else if (depth == 0 && !char.IsWhiteSpace(term[i]) && term[i] is not ('·' or '.' or '∘'))
                {
                    throw new FormatException($"Put each part of a concatenation in brackets, as in (starts with a)(|w| is even).");
                }
            }
            if (depth != 0) throw new FormatException("A bracket is not closed.");
            return groups;
        }

        return [Group(term)];
    }

    private static ConditionGroup Group(string text)
    {
        var conditions = new List<Condition>();
        var previousVerb = "";
        foreach (var raw in Regex.Split(text, @"\s+and\s+|\s*,\s*and\s+", RegexOptions.IgnoreCase))
        {
            var part = raw.Trim();
            if (part.Length == 0) continue;
            // "contains both bba and abb": the second string borrows the phrase before it.
            if (!StartsWithPhrase(part) && previousVerb.Length > 0) part = $"{previousVerb} {part}";
            var (condition, verb) = Condition(part);
            conditions.Add(condition);
            previousVerb = verb;
        }
        if (conditions.Count == 0) throw new FormatException("A group has no condition.");
        return new ConditionGroup(conditions);
    }

    private static (Condition Condition, string Verb) Condition(string text)
    {
        var t = LeadingW().Replace(text.Trim(), "").Replace("’", "'").Trim();
        t = Regex.Replace(t, @"\bboth\s+", "", RegexOptions.IgnoreCase);

        foreach (var (pattern, kind, verb) in TargetPatterns)
        {
            var m = Regex.Match(t, pattern, RegexOptions.IgnoreCase);
            if (m.Success) return (new Condition(kind, Targets(m.Groups["t"].Value)), verb);
        }

        var count = Regex.Match(t, @"^(?:has\s+)?(?<q>at least|at most|exactly)\s+(?<n>\d+)\s+(?:occurrences?\s+of\s+)?(?<t>.+)$", RegexOptions.IgnoreCase);
        if (count.Success)
        {
            var kind = count.Groups["q"].Value.ToLowerInvariant() switch { "at least" => ConditionKind.AtLeast, "at most" => ConditionKind.AtMost, _ => ConditionKind.Exactly };
            return (new Condition(kind, Targets(count.Groups["t"].Value), int.Parse(count.Groups["n"].Value)), "");
        }

        var parity = Regex.Match(t, @"^(?:has\s+)?(?:an?\s+)?(?<p>even|odd)\s+number\s+of\s+(?<t>.+)$", RegexOptions.IgnoreCase);
        if (parity.Success)
        {
            var kind = parity.Groups["p"].Value.Equals("even", StringComparison.OrdinalIgnoreCase) ? ConditionKind.EvenCount : ConditionKind.OddCount;
            return (new Condition(kind, Targets(parity.Groups["t"].Value)), "");
        }

        var divisible = Regex.Match(t, @"^(?:the\s+)?number\s+of\s+(?<t>.+?)\s+(?:in\s+w\s+)?(?:is\s+)?divisible\s+by\s+(?<n>\d+)$", RegexOptions.IgnoreCase);
        if (divisible.Success)
        {
            return (new Condition(ConditionKind.CountDivisibleBy, Targets(divisible.Groups["t"].Value), int.Parse(divisible.Groups["n"].Value)), "");
        }

        var length = Regex.Match(t, @"^(?:\|w\||the\s+length(?:\s+of\s+w)?|length(?:\s+of\s+w)?)\s*(?:is\s+)?(?<rest>.+)$", RegexOptions.IgnoreCase);
        if (length.Success) return (Length(length.Groups["rest"].Value.Trim()), "");

        throw new FormatException($"I could not read \"{text.Trim()}\". Try starts with, ends with, contains, does not contain, at least N, even number of, number of … divisible by N, or |w| ≤ N.");
    }

    private static readonly (string Pattern, ConditionKind Kind, string Verb)[] TargetPatterns =
    [
        (@"^(?:does\s*n[o']?t|does not)\s+(?:start|begin)\s+with\s+(?<t>.+)$", ConditionKind.NotStartsWith, "does not start with"),
        (@"^(?:does\s*n[o']?t|does not)\s+end\s+(?:with|in)\s+(?<t>.+)$", ConditionKind.NotEndsWith, "does not end with"),
        (@"^(?:does\s*n[o']?t|does not)\s+contain\s+(?<t>.+?)(?:\s+as\s+a\s+substring)?$", ConditionKind.NotContains, "does not contain"),
        (@"^(?:starts|begins)\s+with\s+(?<t>.+)$", ConditionKind.StartsWith, "starts with"),
        (@"^ends\s+(?:with|in)\s+(?<t>.+)$", ConditionKind.EndsWith, "ends with"),
        (@"^contains?\s+(?<t>.+?)(?:\s+as\s+(?:a\s+)?substrings?)?$", ConditionKind.Contains, "contains")
    ];

    private static Condition Length(string rest)
    {
        var compare = Regex.Match(rest, @"^(?<op>>=|≥|<=|≤|=|==|>|<|at least|at most)\s*(?<n>\d+)$", RegexOptions.IgnoreCase);
        if (compare.Success)
        {
            var n = int.Parse(compare.Groups["n"].Value);
            return compare.Groups["op"].Value.ToLowerInvariant() switch
            {
                ">=" or "≥" or "at least" => new Condition(ConditionKind.LengthAtLeast, [], n),
                ">" => new Condition(ConditionKind.LengthAtLeast, [], n + 1),
                "<=" or "≤" or "at most" => new Condition(ConditionKind.LengthAtMost, [], n),
                "<" => n == 0 ? throw new FormatException("|w| < 0 describes no string.") : new Condition(ConditionKind.LengthAtMost, [], n - 1),
                _ => new Condition(ConditionKind.LengthExactly, [], n)
            };
        }
        if (Regex.IsMatch(rest, @"^even$", RegexOptions.IgnoreCase)) return new Condition(ConditionKind.LengthEven, []);
        if (Regex.IsMatch(rest, @"^odd$", RegexOptions.IgnoreCase)) return new Condition(ConditionKind.LengthOdd, []);
        var divisible = Regex.Match(rest, @"^divisible\s+by\s+(?<n>\d+)$", RegexOptions.IgnoreCase);
        if (divisible.Success) return new Condition(ConditionKind.LengthDivisibleBy, [], int.Parse(divisible.Groups["n"].Value));
        throw new FormatException($"I could not read the length condition \"|w| {rest}\". Try |w| ≤ 3, |w| > 3, |w| is even or |w| is divisible by 3.");
    }

    /// <summary>"aa or bb", "a's" and "aa, bb" all become the strings to look for.</summary>
    private static List<string> Targets(string text)
    {
        var targets = Regex.Split(text.Trim(), @"\s+or\s+|\s*,\s*", RegexOptions.IgnoreCase)
            .Select(t => Regex.Replace(t.Trim(), @"('s|’s)$", ""))
            .Select(t => t.Trim('"', '\'', ' '))
            .Where(t => t.Length > 0)
            .ToList();
        if (targets.Count == 0 || targets.Any(t => t.Contains(' '))) throw new FormatException($"Write the strings to look for without spaces, as in \"contains aa or bb\", not \"{text.Trim()}\".");
        return targets;
    }

    private static bool StartsWithPhrase(string text)
    {
        var t = LeadingW().Replace(text.Trim(), "").ToLowerInvariant();
        return Phrases.Any(p => t.StartsWith(p, StringComparison.Ordinal));
    }

    /// <summary>Splits at the separator only where a new phrase follows it.</summary>
    private static List<string> SplitBeforePhrase(string text, string separator)
    {
        var parts = new List<string>();
        var current = "";
        foreach (var piece in text.Split(separator, StringSplitOptions.None))
        {
            if (current.Length > 0 && StartsWithPhrase(piece))
            {
                parts.Add(current);
                current = piece;
            }
            else
            {
                current = current.Length == 0 ? piece : $"{current}{separator}{piece}";
            }
        }
        parts.Add(current);
        return parts.Select(p => p.Trim()).Where(p => p.Length > 0).ToList();
    }

    private static List<string> SplitTopLevel(string text, char separator)
    {
        var parts = new List<string>();
        var depth = 0;
        var start = 0;
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == '(') depth++;
            else if (text[i] == ')') depth--;
            else if (text[i] == separator && depth == 0)
            {
                parts.Add(text[start..i]);
                start = i + 1;
            }
        }
        parts.Add(text[start..]);
        return parts.Where(p => p.Trim().Length > 0).ToList();
    }

    [GeneratedRegex(@"^L\s*=\s*\{\s*w\s*(?:∈|in)\s*[^|]*\|\s*(?<body>.*)\}\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex SetBuilder();

    [GeneratedRegex(@"^(?:the\s+string\s+)?w\s+(?=\S)", RegexOptions.IgnoreCase)]
    private static partial Regex LeadingW();
}
