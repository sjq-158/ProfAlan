using ProfAlan.Domain.Automata;
using ProfAlan.Domain.Languages;
using ProfAlan.Domain.Regular;

namespace ProfAlan.Domain.Problems;

/// <summary>The fourteen lessons and the practice problems taken from the midterm and prefinal review notes.</summary>
public static class SampleProblemLibrary
{
    public static readonly IReadOnlyList<Lesson> Lessons =
    [
        new("L1", "Language to regular expression", "regex"),
        new("L2", "Language to DFA", "dfa"),
        new("L3", "Language to NFA", "nfa"),
        new("L4", "NFA to DFA", "nfa"),
        new("L5", "NFA with e-moves to DFA", "nfa"),
        new("L6", "DFA to regular expression", "regex"),
        new("L7", "Regular expression to NFA", "regex"),
        new("L8", "Properties of finite automata", "dfa"),
        new("L9", "Applications of finite automata", "dfa"),
        new("L10", "Pumping theorem", "dfa"),
        new("L11", "Context-free grammars", "cfg"),
        new("L12", "Regular grammars", "cfg"),
        new("L13", "Pushdown automata", "pda"),
        new("L14", "Turing machines", "tm")
    ];

    public static Lesson LessonFor(string code) => Lessons.First(l => l.Code == code);

    public static SampleProblem? Find(string? id) => All.FirstOrDefault(p => p.Id == id);

    private static Condition C(ConditionKind kind, string target = "", int count = 0) =>
        target.Length == 0 ? new Condition(kind, [], count) : new Condition(kind, target, count);

    private static LanguageRule Rule(params Condition[] conditions) => LanguageRule.Single(conditions);

    private static LanguageRule Either(params Condition[] alternatives) =>
        new(alternatives.Select(c => new ConditionGroup([c])).ToArray());

    private static string Set(string property) => $"L = {{ w ∈ {{a, b}}* | {property} }}";

    private static int Count(string w, char c) => w.Count(x => x == c);

    public static readonly IReadOnlyList<SampleProblem> All =
    [
        // L1: identify the regular expression from the language (Quiz 1 and the old exams).
        new() { Id = "re-aa-bb", Lesson = "L1", Statement = Set("w starts with aa and ends with bb"), Answer = AnswerKind.Regex, Source = "Quiz 1",
            Rule = Rule(C(ConditionKind.StartsWith, "aa"), C(ConditionKind.EndsWith, "bb")), ModelAnswer = "aa(a+b)*bb" },
        new() { Id = "re-aa-or-bb", Lesson = "L1", Statement = Set("w contains aa or bb as a substring"), Answer = AnswerKind.Regex, Source = "Quiz 1",
            Rule = Rule(new Condition(ConditionKind.Contains, ["aa", "bb"])), ModelAnswer = "(a+b)*(aa+bb)(a+b)*" },
        new() { Id = "re-aa-and-bb", Lesson = "L1", Statement = Set("w contains aa and bb as substrings"), Answer = AnswerKind.Regex, Source = "Quiz 1",
            Rule = Rule(C(ConditionKind.Contains, "aa"), C(ConditionKind.Contains, "bb")),
            ModelAnswer = "(a+b)*(aa(a+b)*bb + bb(a+b)*aa)(a+b)*" },
        new() { Id = "re-len-le-3", Lesson = "L1", Statement = Set("|w| ≤ 3"), Answer = AnswerKind.Regex, Source = "Quiz 1",
            Rule = Rule(C(ConditionKind.LengthAtMost, count: 3)), ModelAnswer = "(e+a+b)(e+a+b)(e+a+b)" },
        new() { Id = "re-len-gt-3", Lesson = "L1", Statement = Set("|w| > 3"), Answer = AnswerKind.Regex, Source = "Quiz 1",
            Rule = Rule(C(ConditionKind.LengthAtLeast, count: 4)), ModelAnswer = "(a+b)(a+b)(a+b)(a+b)(a+b)*" },
        new() { Id = "re-b-div-3", Lesson = "L1", Statement = Set("the number of b's in w is divisible by 3"), Answer = AnswerKind.Regex, Source = "Old exam",
            Rule = Rule(C(ConditionKind.CountDivisibleBy, "b", 3)), ModelAnswer = "a*(ba*ba*ba*)*" },
        new() { Id = "re-aa-bb-odd", Lesson = "L1", Statement = Set("w starts with aa, ends with bb, and |w| is odd"), Answer = AnswerKind.Regex, Source = "Old exam",
            Rule = Rule(C(ConditionKind.StartsWith, "aa"), C(ConditionKind.EndsWith, "bb"), C(ConditionKind.LengthOdd)), ModelAnswer = "aa(a+b)(aa+ab+ba+bb)*bb" },
        new() { Id = "re-not-start-bbb", Lesson = "L1", Statement = Set("w does not start with bbb"), Answer = AnswerKind.Regex, Source = "Old exam",
            Rule = Rule(C(ConditionKind.NotStartsWith, "bbb")), ModelAnswer = "e + b + bb + (a + ba + bba)(a+b)*" },
        new() { Id = "re-aa-or-bb-even", Lesson = "L1", Statement = Set("w contains aa or bb as a substring and |w| is even"), Answer = AnswerKind.Regex, Source = "Old exam",
            Rule = Rule(new Condition(ConditionKind.Contains, ["aa", "bb"]), C(ConditionKind.LengthEven)) },
        new() { Id = "re-not-end-ab", Lesson = "L1", Statement = Set("w does not end with ab"), Answer = AnswerKind.Regex, Source = "Old exam",
            Rule = Rule(C(ConditionKind.NotEndsWith, "ab")), ModelAnswer = "e + a + b + (a+b)*(aa+bb+ba)" },
        new() { Id = "re-4-a", Lesson = "L1", Statement = Set("w contains at least 4 occurrences of a"), Answer = AnswerKind.Regex, Source = "Previous midterm",
            Rule = Rule(C(ConditionKind.AtLeast, "a", 4)), ModelAnswer = "(a+b)*a(a+b)*a(a+b)*a(a+b)*a(a+b)*" },
        new() { Id = "re-ba-ab-aaa", Lesson = "L1", Statement = Set("w starts with ba, ends with ab, and contains aaa"), Answer = AnswerKind.Regex, Source = "Previous midterm",
            Rule = Rule(C(ConditionKind.StartsWith, "ba"), C(ConditionKind.EndsWith, "ab"), C(ConditionKind.Contains, "aaa")), ModelAnswer = "ba(a+b)*aaa(a+b)*ab + baaa(a+b)*ab + ba(a+b)*aaab + baaab" },
        new() { Id = "re-not-aba", Lesson = "L1", Statement = Set("w does not contain aba"), Answer = AnswerKind.Regex, Source = "Previous midterm",
            Rule = Rule(C(ConditionKind.NotContains, "aba")), ModelAnswer = "b*(aa*bbb*)*(e + aa* + aa*b)" },
        new() { Id = "re-not-bbb", Lesson = "L1", Statement = Set("w does not contain bbb"), Answer = AnswerKind.Regex, Source = "Previous midterm",
            Rule = Rule(C(ConditionKind.NotContains, "bbb")), ModelAnswer = "(a+ba+bba)*(e+b+bb)" },

        // L2: identify the DFA from the language (Quiz 2).
        new() { Id = "dfa-start-aab", Lesson = "L2", Statement = Set("w starts with aab"), Answer = AnswerKind.Dfa, Source = "Quiz 2", Rule = Rule(C(ConditionKind.StartsWith, "aab")) },
        new() { Id = "dfa-bba", Lesson = "L2", Statement = Set("w contains bba as a substring"), Answer = AnswerKind.Dfa, Source = "Quiz 2", Rule = Rule(C(ConditionKind.Contains, "bba")) },
        new() { Id = "dfa-end-aab", Lesson = "L2", Statement = Set("w ends in aab"), Answer = AnswerKind.Dfa, Source = "Quiz 2", Rule = Rule(C(ConditionKind.EndsWith, "aab")) },
        new() { Id = "dfa-len-3", Lesson = "L2", Statement = Set("|w| is divisible by 3"), Answer = AnswerKind.Dfa, Source = "Quiz 2", Rule = Rule(C(ConditionKind.LengthDivisibleBy, count: 3)) },
        new() { Id = "dfa-not-aaa", Lesson = "L2", Statement = Set("w does not contain aaa as a substring"), Answer = AnswerKind.Dfa, Source = "Quiz 2", Rule = Rule(C(ConditionKind.NotContains, "aaa")) },
        new() { Id = "dfa-not-bbba", Lesson = "L2", Statement = Set("w does not contain bbba as a substring"), Answer = AnswerKind.Dfa, Source = "Class example", Rule = Rule(C(ConditionKind.NotContains, "bbba")) },

        // L3: identify the NFA from the language.
        new() { Id = "nfa-bbaa", Lesson = "L3", Statement = Set("w contains bbaa as a substring"), Answer = AnswerKind.Nfa, Source = "Midterm review", Rule = Rule(C(ConditionKind.Contains, "bbaa")) },
        new() { Id = "nfa-abba", Lesson = "L3", Statement = Set("w starts with abba"), Answer = AnswerKind.Nfa, Source = "Midterm review", Rule = Rule(C(ConditionKind.StartsWith, "abba")) },
        new() { Id = "nfa-baab", Lesson = "L3", Statement = Set("w ends with baab"), Answer = AnswerKind.Nfa, Source = "Midterm review", Rule = Rule(C(ConditionKind.EndsWith, "baab")) },
        new() { Id = "nfa-bab-or-aba", Lesson = "L3", Statement = Set("w starts with bab or ends with aba"), Answer = AnswerKind.Nfa, Source = "Midterm review",
            Rule = Either(C(ConditionKind.StartsWith, "bab"), C(ConditionKind.EndsWith, "aba")) },
        new() { Id = "nfa-not-aabb", Lesson = "L3", Statement = Set("w does not contain aabb as a substring"), Answer = AnswerKind.Nfa, Source = "Midterm review", Rule = Rule(C(ConditionKind.NotContains, "aabb")) },
        new() { Id = "nfa-bba-abb", Lesson = "L3", Statement = Set("w contains both bba and abb"), Answer = AnswerKind.Nfa, Source = "Old exam",
            Rule = Rule(C(ConditionKind.Contains, "bba"), C(ConditionKind.Contains, "abb")) },

        // L4 and L5: convert the given NFA to a DFA.
        new() { Id = "subset-baab", Lesson = "L4", Statement = "Convert the NFA for L = { w | w ends with baab } to an equivalent DFA.", Answer = AnswerKind.Dfa, Source = "Midterm review",
            Given = () => PatternMachines.Nfa(new PatternLanguage(PatternRelation.EndsWith, "baab", false)) },
        new() { Id = "subset-bbaa", Lesson = "L4", Statement = "Convert the NFA for L = { w | w contains bbaa } to an equivalent DFA.", Answer = AnswerKind.Dfa, Source = "Midterm review",
            Given = () => PatternMachines.Nfa(new PatternLanguage(PatternRelation.Contains, "bbaa", false)) },
        new() { Id = "subset-ab-ba", Lesson = "L4", Statement = "Convert this NFA to a DFA. It guesses where the final ab or ba begins.", Answer = AnswerKind.Dfa, Source = "Class example",
            Given = () => EpsilonNfa.FromRegex(RegexParser.Parse("(a+b)*(ab+ba)")).ToAutomaton("ab") },
        new() { Id = "eps-bab-aba", Lesson = "L5", Statement = "Convert the NFA with e-moves for L = { w | w starts with bab or ends with aba } to a DFA.", Answer = AnswerKind.Dfa, Source = "Midterm review",
            Given = StartsBabOrEndsAba },
        new() { Id = "eps-thompson", Lesson = "L5", Statement = "This NFA with e-moves comes from Thompson's construction for (a+b)*ab. Convert it to a DFA.", Answer = AnswerKind.Dfa, Source = "Class example",
            Given = () => EpsilonNfa.FromRegex(RegexParser.Parse("(a+b)*ab")).ToAutomaton("ab") },

        // L6: DFA to regular expression.
        new() { Id = "elim-bba", Lesson = "L6", Statement = "Find a regular expression for the language of this DFA (w contains bba).", Answer = AnswerKind.Regex, Source = "Quiz 2",
            Given = () => Rule(C(ConditionKind.Contains, "bba")).ToDfa().ToAutomaton(), ModelAnswer = "(a+b)*bba(a+b)*" },
        new() { Id = "elim-len-3", Lesson = "L6", Statement = "Find a regular expression for the language of this DFA (|w| divisible by 3).", Answer = AnswerKind.Regex, Source = "Quiz 2",
            Given = () => Rule(C(ConditionKind.LengthDivisibleBy, count: 3)).ToDfa().ToAutomaton(), ModelAnswer = "((a+b)(a+b)(a+b))*" },
        new() { Id = "elim-odd-b", Lesson = "L6", Statement = "Find a regular expression for the language of this DFA.", Answer = AnswerKind.Regex, Source = "Class example",
            Given = () => Rule(C(ConditionKind.OddCount, "b")).ToDfa().ToAutomaton(), ModelAnswer = "a*b(a+ba*b)*" },

        // L7: regular expression to NFA.
        new() { Id = "thompson-aa-bb", Lesson = "L7", Statement = "Build an NFA for the regular expression aa(a+b)*bb.", Answer = AnswerKind.Nfa, Source = "Quiz 1", GivenRegex = "aa(a+b)*bb" },
        new() { Id = "thompson-aa-or-bb", Lesson = "L7", Statement = "Build an NFA for the regular expression (a+b)*(aa+bb)(a+b)*.", Answer = AnswerKind.Nfa, Source = "Quiz 1", GivenRegex = "(a+b)*(aa+bb)(a+b)*" },
        new() { Id = "thompson-b3", Lesson = "L7", Statement = "Build an NFA for the regular expression a*(ba*ba*ba*)*.", Answer = AnswerKind.Nfa, Source = "Old exam", GivenRegex = "a*(ba*ba*ba*)*" },

        // L8: closure properties.
        new() { Id = "prop-union", Lesson = "L8", Statement = "L₁ = { w | w starts with ab }, L₂ = { w | w ends with ba }. Build an NFA for L₁ + L₂ (union).", Answer = AnswerKind.Nfa, Source = "Class example",
            Rule = Either(C(ConditionKind.StartsWith, "ab"), C(ConditionKind.EndsWith, "ba")) },
        new() { Id = "prop-intersection", Lesson = "L8", Statement = "L₁ = { w | w contains aa }, L₂ = { w | |w| is even }. Build a DFA for L₁ ∩ L₂ with the product construction.", Answer = AnswerKind.Dfa, Source = "Class example",
            Rule = Rule(C(ConditionKind.Contains, "aa"), C(ConditionKind.LengthEven)) },
        new() { Id = "prop-complement", Lesson = "L8", Statement = "Build a DFA for the complement of L = { w | w contains aba }.", Answer = AnswerKind.Dfa, Source = "Previous midterm",
            Rule = Rule(C(ConditionKind.NotContains, "aba")) },
        new() { Id = "prop-concat", Lesson = "L8", Statement = "L₁ = { w | w starts with a }, L₂ = { w | w has an odd number of b's }. Build an NFA for the concatenation L₁L₂.", Answer = AnswerKind.Nfa, Source = "Class example",
            Rule = new LanguageRule([new ConditionGroup([C(ConditionKind.StartsWith, "a")]), new ConditionGroup([C(ConditionKind.OddCount, "b")])], [LanguageJoin.Concat]) },
        new() { Id = "prop-star", Lesson = "L8", Statement = "Build an NFA for the Kleene star (ab + b)*.", Answer = AnswerKind.Nfa, Source = "Class example", GivenRegex = "(ab+b)*" },

        // L9: applications.
        new() { Id = "app-div-3", Lesson = "L9", Statement = "A binary number w ∈ {0, 1}* is read from its most significant bit. Build a DFA that accepts the numbers divisible by 3 (take e as 0).", Answer = AnswerKind.Dfa, Alphabet = "01", Source = "Class example",
            Member = w => w.Aggregate(0, (r, c) => (r * 2 + (c - '0')) % 3) == 0 },
        new() { Id = "app-parity", Lesson = "L9", Statement = "A parity checker reads a message w ∈ {0, 1}*. Build a DFA that accepts when w has an even number of 1s.", Answer = AnswerKind.Dfa, Alphabet = "01", Source = "Class example",
            Member = w => w.Count(c => c == '1') % 2 == 0 },
        new() { Id = "app-detector", Lesson = "L9", Statement = "A sequence detector raises its output after the input ends in 101. Build a DFA over {0, 1} for the strings that end in 101.", Answer = AnswerKind.Dfa, Alphabet = "01", Source = "Class example",
            Member = w => w.EndsWith("101", StringComparison.Ordinal) },

        // L10: the pumping theorem (written answers).
        new() { Id = "pump-anbn", Lesson = "L10", Statement = "Use the pumping theorem to show that L = { aⁿbⁿ | n ≥ 0 } is not regular.", Answer = AnswerKind.Text, Source = "Class example",
            Member = w => w.Length % 2 == 0 && w == new string('a', w.Length / 2) + new string('b', w.Length / 2),
            ModelAnswer = "Suppose L is regular with pumping length p. Take w = aᵖbᵖ ∈ L, |w| ≥ p. Any split w = xyz with |xy| ≤ p and |y| ≥ 1 has y = aᵏ, k ≥ 1. Then xy²z = aᵖ⁺ᵏbᵖ has more a's than b's, so it is not in L. This contradicts the theorem, so L is not regular." },
        new() { Id = "pump-palindrome", Lesson = "L10", Statement = "Use the pumping theorem to show that L = { wwᴿ | w ∈ {a, b}* } is not regular.", Answer = AnswerKind.Text, Source = "Prefinal review",
            Member = w => w.Length % 2 == 0 && w.SequenceEqual(w.Reverse()),
            ModelAnswer = "Suppose L is regular with pumping length p. Take w = aᵖbbaᵖ ∈ L. Since |xy| ≤ p, y = aᵏ with k ≥ 1. Pumping down gives xz = aᵖ⁻ᵏbbaᵖ, which is not a palindrome, so xz ∉ L. Contradiction." },
        new() { Id = "pump-equal", Lesson = "L10", Statement = "Use the pumping theorem to show that L = { w | w has as many a's as b's } is not regular.", Answer = AnswerKind.Text, Source = "Class example",
            Member = w => Count(w, 'a') == Count(w, 'b'),
            ModelAnswer = "Suppose L is regular with pumping length p. Take w = aᵖbᵖ ∈ L. With |xy| ≤ p, y = aᵏ, k ≥ 1, and xy²z = aᵖ⁺ᵏbᵖ has more a's than b's. So L is not regular." },

        // L11: context-free grammars (prefinal review).
        new() { Id = "cfg-anbn", Lesson = "L11", Statement = "L = { aⁿbⁿ | n ≥ 0 }. Give a context-free grammar for L.", Answer = AnswerKind.Grammar, Source = "Prefinal review",
            Member = w => w.Length % 2 == 0 && w == new string('a', w.Length / 2) + new string('b', w.Length / 2), ModelAnswer = "S → aSb | e" },
        new() { Id = "cfg-anbmcmdn", Lesson = "L11", Statement = "L = { aⁿbᵐcᵐdⁿ | n, m ≥ 0 } over {a, b, c, d}. Give a context-free grammar for L.", Answer = AnswerKind.Grammar, Alphabet = "abcd", Source = "Prefinal review",
            Member = w => Nested(w, 'a', 'b', 'c', 'd'), ModelAnswer = "S → aSd | A\nA → bAc | e" },
        new() { Id = "cfg-ancmdmbn", Lesson = "L11", Statement = "L = { aⁿcᵐdᵐbⁿ | n, m ≥ 0 } over {a, b, c, d}. Give a context-free grammar for L.", Answer = AnswerKind.Grammar, Alphabet = "abcd", Source = "Prefinal review",
            Member = w => Nested(w, 'a', 'c', 'd', 'b'), ModelAnswer = "S → aSb | A\nA → cAd | e" },
        new() { Id = "cfg-twice", Lesson = "L11", Statement = "L = { w ∈ {a, b}* | w has twice as many a's as b's }. Give a context-free grammar for L.", Answer = AnswerKind.Grammar, Source = "Prefinal review",
            Member = w => Count(w, 'a') == 2 * Count(w, 'b'), ModelAnswer = "S → SS | aSaSbS | aSbSaS | bSaSaS | e" },
        new() { Id = "cfg-palindrome", Lesson = "L11", Statement = "L = { w ∈ {a, b}* | w = wᴿ } (palindromes). Give a context-free grammar for L.", Answer = AnswerKind.Grammar, Source = "Prefinal review",
            Member = w => w.SequenceEqual(w.Reverse()), ModelAnswer = "S → aSa | bSb | a | b | e" },
        new() { Id = "cfg-aaa-bbb", Lesson = "L11", Statement = Set("w starts and ends with aaa and contains bbb") + ". Give a context-free grammar for L.", Answer = AnswerKind.Grammar, Source = "Prefinal review",
            Rule = Rule(C(ConditionKind.StartsWith, "aaa"), C(ConditionKind.EndsWith, "aaa"), C(ConditionKind.Contains, "bbb")), ModelAnswer = "S → aaaAbbbAaaa\nA → aA | bA | e" },

        // L12: regular grammars.
        new() { Id = "rg-aaa-bbb", Lesson = "L12", Statement = Set("w starts and ends with aaa and contains bbb") + ". Give a regular grammar for L.", Answer = AnswerKind.RegularGrammar, Source = "Prefinal review",
            Rule = Rule(C(ConditionKind.StartsWith, "aaa"), C(ConditionKind.EndsWith, "aaa"), C(ConditionKind.Contains, "bbb")) },
        new() { Id = "rg-not-baba", Lesson = "L12", Statement = Set("w does not end with baba") + ". Give a regular grammar for L.", Answer = AnswerKind.RegularGrammar, Source = "Prefinal review",
            Rule = Rule(C(ConditionKind.NotEndsWith, "baba")) },
        new() { Id = "rg-not-bbaa", Lesson = "L12", Statement = Set("w does not contain bbaa") + ". Give a regular grammar for L.", Answer = AnswerKind.RegularGrammar, Source = "Prefinal review",
            Rule = Rule(C(ConditionKind.NotContains, "bbaa")) },
        new() { Id = "rg-bb-aaa", Lesson = "L12", Statement = Set("w starts and ends with bb and contains aaa") + ". Give a regular grammar for L.", Answer = AnswerKind.RegularGrammar, Source = "Prefinal review",
            Rule = Rule(C(ConditionKind.StartsWith, "bb"), C(ConditionKind.EndsWith, "bb"), C(ConditionKind.Contains, "aaa")) },

        // L13: pushdown automata.
        new() { Id = "pda-anbn", Lesson = "L13", Statement = "L = { aⁿbⁿ | n ≥ 0 }. Build a PDA for L.", Answer = AnswerKind.Pda, Source = "Prefinal review",
            Member = w => w.Length % 2 == 0 && w == new string('a', w.Length / 2) + new string('b', w.Length / 2), ModelAnswer = "S → aSb | e" },
        new() { Id = "pda-ancmdmbn", Lesson = "L13", Statement = "L = { aⁿcᵐdᵐbⁿ | n, m ≥ 0 } over {a, b, c, d}. Build a PDA for L.", Answer = AnswerKind.Pda, Alphabet = "abcd", Source = "Prefinal review",
            Member = w => Nested(w, 'a', 'c', 'd', 'b'), ModelAnswer = "S → aSb | A\nA → cAd | e" },
        new() { Id = "pda-equal", Lesson = "L13", Statement = "L = { w ∈ {a, b}* | w has as many a's as b's }. Build a PDA for L.", Answer = AnswerKind.Pda, Source = "Prefinal review",
            Member = w => Count(w, 'a') == Count(w, 'b'), ModelAnswer = "S → aSbS | bSaS | e" },
        new() { Id = "pda-wwr", Lesson = "L13", Statement = "L = { wwᴿ | w ∈ {a, b}* }. Build a PDA for L.", Answer = AnswerKind.Pda, Source = "Prefinal review",
            Member = w => w.Length % 2 == 0 && w.SequenceEqual(w.Reverse()), ModelAnswer = "S → aSa | bSb | e" },
        new() { Id = "pda-not-baba", Lesson = "L13", Statement = Set("w does not end with baba") + ". Build a PDA (start from a DFA).", Answer = AnswerKind.Pda, Source = "Prefinal review",
            Rule = Rule(C(ConditionKind.NotEndsWith, "baba")) },

        // L14: Turing machines in the class notation.
        new() { Id = "tm-starts-aaa", Lesson = "L14", Statement = Set("w starts with aaa") + ". Build a Turing machine that leaves Y or N.", Answer = AnswerKind.Turing, Source = "Turing machine notes",
            Rule = Rule(C(ConditionKind.StartsWith, "aaa")) },
        new() { Id = "tm-contains-aaa", Lesson = "L14", Statement = Set("w contains aaa") + ". Build a Turing machine that leaves Y or N.", Answer = AnswerKind.Turing, Source = "Turing machine notes",
            Rule = Rule(C(ConditionKind.Contains, "aaa")) },
        new() { Id = "tm-ends-aaa", Lesson = "L14", Statement = Set("w ends with aaa") + ". Build a Turing machine that leaves Y or N.", Answer = AnswerKind.Turing, Source = "Turing machine notes",
            Rule = Rule(C(ConditionKind.EndsWith, "aaa")) },
        new() { Id = "tm-not-bbba", Lesson = "L14", Statement = Set("w does not contain bbba") + ". Build a Turing machine that leaves Y or N.", Answer = AnswerKind.Turing, Source = "Turing machine notes",
            Rule = Rule(C(ConditionKind.NotContains, "bbba")) },
        new() { Id = "tm-len-4", Lesson = "L14", Statement = Set("|w| is divisible by 4") + ". Build a Turing machine that leaves Y or N.", Answer = AnswerKind.Turing, Source = "Class example",
            Rule = Rule(C(ConditionKind.LengthDivisibleBy, count: 4)) }
    ];

    /// <summary>Strings x₁ⁿ x₂ᵐ x₃ᵐ x₄ⁿ.</summary>
    private static bool Nested(string w, char outerOpen, char innerOpen, char innerClose, char outerClose)
    {
        var i = 0;
        int Run(char c)
        {
            var start = i;
            while (i < w.Length && w[i] == c) i++;
            return i - start;
        }
        var n1 = Run(outerOpen);
        var m1 = Run(innerOpen);
        var m2 = Run(innerClose);
        var n2 = Run(outerClose);
        return i == w.Length && n1 == n2 && m1 == m2;
    }

    /// <summary>The e-NFA from the notes: e-arrows from q0 to a "starts with bab" branch and an "ends with aba" branch.</summary>
    private static Automaton StartsBabOrEndsAba()
    {
        var m = new Automaton { Kind = MachineKind.Nfa, Name = "NFA with e-moves", Alphabet = ['a', 'b'] };
        foreach (var (name, final) in new[] { ("q0", false), ("q1", false), ("q2", true), ("q3", false), ("q4", true) })
        {
            m.States.Add(new StateNode { Name = name, IsInitial = name == "q0", IsFinal = final });
        }
        void Arrow(string from, string read, string to) => m.Transitions.Add(new TransitionRule { From = from, To = to, Read = read });
        Arrow("q0", "", "q1");
        Arrow("q0", "", "q3");
        Arrow("q1", "bab", "q2");
        Arrow("q2", "a", "q2");
        Arrow("q2", "b", "q2");
        Arrow("q3", "a", "q3");
        Arrow("q3", "b", "q3");
        Arrow("q3", "aba", "q4");
        m.ArrangeLeftToRight();
        return m;
    }
}
