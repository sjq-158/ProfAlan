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
        new() { Id = "re-aa-bb", Title = "Starts with aa, ends with bb", Difficulty = Difficulty.Beginner, Lesson = "L1", Statement = Set("w starts with aa and ends with bb"), Answer = AnswerKind.Regex, Source = "Quiz 1",
            Rule = Rule(C(ConditionKind.StartsWith, "aa"), C(ConditionKind.EndsWith, "bb")), ModelAnswer = "aa(a+b)*bb" },
        new() { Id = "re-aa-or-bb", Title = "Contains aa or bb", Difficulty = Difficulty.Beginner, Lesson = "L1", Statement = Set("w contains aa or bb as a substring"), Answer = AnswerKind.Regex, Source = "Quiz 1",
            Rule = Rule(new Condition(ConditionKind.Contains, ["aa", "bb"])), ModelAnswer = "(a+b)*(aa+bb)(a+b)*" },
        new() { Id = "re-aa-and-bb", Title = "Contains aa and bb", Difficulty = Difficulty.Intermediate, Lesson = "L1", Statement = Set("w contains aa and bb as substrings"), Answer = AnswerKind.Regex, Source = "Quiz 1",
            Rule = Rule(C(ConditionKind.Contains, "aa"), C(ConditionKind.Contains, "bb")),
            ModelAnswer = "(a+b)*(aa(a+b)*bb + bb(a+b)*aa)(a+b)*" },
        new() { Id = "re-len-le-3", Title = "Length at most 3", Difficulty = Difficulty.Beginner, Lesson = "L1", Statement = Set("|w| ≤ 3"), Answer = AnswerKind.Regex, Source = "Quiz 1",
            Rule = Rule(C(ConditionKind.LengthAtMost, count: 3)), ModelAnswer = "(e+a+b)(e+a+b)(e+a+b)" },
        new() { Id = "re-len-gt-3", Title = "Length greater than 3", Difficulty = Difficulty.Beginner, Lesson = "L1", Statement = Set("|w| > 3"), Answer = AnswerKind.Regex, Source = "Quiz 1",
            Rule = Rule(C(ConditionKind.LengthAtLeast, count: 4)), ModelAnswer = "(a+b)(a+b)(a+b)(a+b)(a+b)*" },
        new() { Id = "re-b-div-3", Title = "Number of b's divisible by 3", Difficulty = Difficulty.Intermediate, Lesson = "L1", Statement = Set("the number of b's in w is divisible by 3"), Answer = AnswerKind.Regex, Source = "Old exam",
            Rule = Rule(C(ConditionKind.CountDivisibleBy, "b", 3)), ModelAnswer = "a*(ba*ba*ba*)*" },
        new() { Id = "re-aa-bb-odd", Title = "Starts with aa, ends with bb, odd length", Difficulty = Difficulty.Advanced, Lesson = "L1", Statement = Set("w starts with aa, ends with bb, and |w| is odd"), Answer = AnswerKind.Regex, Source = "Old exam",
            Rule = Rule(C(ConditionKind.StartsWith, "aa"), C(ConditionKind.EndsWith, "bb"), C(ConditionKind.LengthOdd)), ModelAnswer = "aa(a+b)(aa+ab+ba+bb)*bb" },
        new() { Id = "re-not-start-bbb", Title = "Does not start with bbb", Difficulty = Difficulty.Intermediate, Lesson = "L1", Statement = Set("w does not start with bbb"), Answer = AnswerKind.Regex, Source = "Old exam",
            Rule = Rule(C(ConditionKind.NotStartsWith, "bbb")), ModelAnswer = "e + b + bb + (a + ba + bba)(a+b)*" },
        new() { Id = "re-aa-or-bb-even", Title = "Contains aa or bb, even length", Difficulty = Difficulty.Advanced, Lesson = "L1", Statement = Set("w contains aa or bb as a substring and |w| is even"), Answer = AnswerKind.Regex, Source = "Old exam",
            Rule = Rule(new Condition(ConditionKind.Contains, ["aa", "bb"]), C(ConditionKind.LengthEven)) },
        new() { Id = "re-not-end-ab", Title = "Does not end with ab", Difficulty = Difficulty.Intermediate, Lesson = "L1", Statement = Set("w does not end with ab"), Answer = AnswerKind.Regex, Source = "Old exam",
            Rule = Rule(C(ConditionKind.NotEndsWith, "ab")), ModelAnswer = "e + a + b + (a+b)*(aa+bb+ba)" },
        new() { Id = "re-4-a", Title = "At least four a's", Difficulty = Difficulty.Beginner, Lesson = "L1", Statement = Set("w contains at least 4 occurrences of a"), Answer = AnswerKind.Regex, Source = "Previous midterm",
            Rule = Rule(C(ConditionKind.AtLeast, "a", 4)), ModelAnswer = "(a+b)*a(a+b)*a(a+b)*a(a+b)*a(a+b)*" },
        new() { Id = "re-ba-ab-aaa", Title = "Starts with ba, ends with ab, contains aaa", Difficulty = Difficulty.Advanced, Lesson = "L1", Statement = Set("w starts with ba, ends with ab, and contains aaa"), Answer = AnswerKind.Regex, Source = "Previous midterm",
            Rule = Rule(C(ConditionKind.StartsWith, "ba"), C(ConditionKind.EndsWith, "ab"), C(ConditionKind.Contains, "aaa")), ModelAnswer = "ba(a+b)*aaa(a+b)*ab + baaa(a+b)*ab + ba(a+b)*aaab + baaab" },
        new() { Id = "re-not-aba", Title = "Does not contain aba", Difficulty = Difficulty.Advanced, Lesson = "L1", Statement = Set("w does not contain aba"), Answer = AnswerKind.Regex, Source = "Previous midterm",
            Rule = Rule(C(ConditionKind.NotContains, "aba")), ModelAnswer = "b*(aa*bbb*)*(e + aa* + aa*b)" },
        new() { Id = "re-not-bbb", Title = "Does not contain bbb", Difficulty = Difficulty.Intermediate, Lesson = "L1", Statement = Set("w does not contain bbb"), Answer = AnswerKind.Regex, Source = "Previous midterm",
            Rule = Rule(C(ConditionKind.NotContains, "bbb")), ModelAnswer = "(a+ba+bba)*(e+b+bb)" },

        // L2: identify the DFA from the language (Quiz 2).
        new() { Id = "dfa-start-aab", Title = "Starts with aab", Difficulty = Difficulty.Beginner, Lesson = "L2", Statement = Set("w starts with aab"), Answer = AnswerKind.Dfa, Source = "Quiz 2", Rule = Rule(C(ConditionKind.StartsWith, "aab")) },
        new() { Id = "dfa-bba", Title = "Contains bba", Difficulty = Difficulty.Beginner, Lesson = "L2", Statement = Set("w contains bba as a substring"), Answer = AnswerKind.Dfa, Source = "Quiz 2", Rule = Rule(C(ConditionKind.Contains, "bba")) },
        new() { Id = "dfa-end-aab", Title = "Ends in aab", Difficulty = Difficulty.Intermediate, Lesson = "L2", Statement = Set("w ends in aab"), Answer = AnswerKind.Dfa, Source = "Quiz 2", Rule = Rule(C(ConditionKind.EndsWith, "aab")) },
        new() { Id = "dfa-len-3", Title = "Length divisible by 3", Difficulty = Difficulty.Beginner, Lesson = "L2", Statement = Set("|w| is divisible by 3"), Answer = AnswerKind.Dfa, Source = "Quiz 2", Rule = Rule(C(ConditionKind.LengthDivisibleBy, count: 3)) },
        new() { Id = "dfa-not-aaa", Title = "Does not contain aaa", Difficulty = Difficulty.Intermediate, Lesson = "L2", Statement = Set("w does not contain aaa as a substring"), Answer = AnswerKind.Dfa, Source = "Quiz 2", Rule = Rule(C(ConditionKind.NotContains, "aaa")) },
        new() { Id = "dfa-not-bbba", Title = "Does not contain bbba", Difficulty = Difficulty.Intermediate, Lesson = "L2", Statement = Set("w does not contain bbba as a substring"), Answer = AnswerKind.Dfa, Source = "Class example", Rule = Rule(C(ConditionKind.NotContains, "bbba")) },

        // L3: identify the NFA from the language.
        new() { Id = "nfa-bbaa", Title = "Contains bbaa", Difficulty = Difficulty.Beginner, Lesson = "L3", Statement = Set("w contains bbaa as a substring"), Answer = AnswerKind.Nfa, Source = "Midterm review", Rule = Rule(C(ConditionKind.Contains, "bbaa")) },
        new() { Id = "nfa-abba", Title = "Starts with abba", Difficulty = Difficulty.Beginner, Lesson = "L3", Statement = Set("w starts with abba"), Answer = AnswerKind.Nfa, Source = "Midterm review", Rule = Rule(C(ConditionKind.StartsWith, "abba")) },
        new() { Id = "nfa-baab", Title = "Ends with baab", Difficulty = Difficulty.Beginner, Lesson = "L3", Statement = Set("w ends with baab"), Answer = AnswerKind.Nfa, Source = "Midterm review", Rule = Rule(C(ConditionKind.EndsWith, "baab")) },
        new() { Id = "nfa-bab-or-aba", Title = "Starts with bab or ends with aba", Difficulty = Difficulty.Intermediate, Lesson = "L3", Statement = Set("w starts with bab or ends with aba"), Answer = AnswerKind.Nfa, Source = "Midterm review",
            Rule = Either(C(ConditionKind.StartsWith, "bab"), C(ConditionKind.EndsWith, "aba")) },
        new() { Id = "nfa-not-aabb", Title = "Does not contain aabb", Difficulty = Difficulty.Intermediate, Lesson = "L3", Statement = Set("w does not contain aabb as a substring"), Answer = AnswerKind.Nfa, Source = "Midterm review", Rule = Rule(C(ConditionKind.NotContains, "aabb")) },
        new() { Id = "nfa-bba-abb", Title = "Contains both bba and abb", Difficulty = Difficulty.Advanced, Lesson = "L3", Statement = Set("w contains both bba and abb"), Answer = AnswerKind.Nfa, Source = "Old exam",
            Rule = Rule(C(ConditionKind.Contains, "bba"), C(ConditionKind.Contains, "abb")) },

        // L4 and L5: convert the given NFA to a DFA.
        new() { Id = "subset-baab", Title = "Ends with baab", Difficulty = Difficulty.Beginner, Lesson = "L4", Statement = "Convert the NFA for L = { w | w ends with baab } to an equivalent DFA.", Answer = AnswerKind.Dfa, Source = "Midterm review",
            Given = () => PatternMachines.Nfa(new PatternLanguage(PatternRelation.EndsWith, "baab", false)) },
        new() { Id = "subset-bbaa", Title = "Contains bbaa", Difficulty = Difficulty.Intermediate, Lesson = "L4", Statement = "Convert the NFA for L = { w | w contains bbaa } to an equivalent DFA.", Answer = AnswerKind.Dfa, Source = "Midterm review",
            Given = () => PatternMachines.Nfa(new PatternLanguage(PatternRelation.Contains, "bbaa", false)) },
        new() { Id = "subset-ab-ba", Title = "Ends with ab or ba", Difficulty = Difficulty.Intermediate, Lesson = "L4", Statement = "Convert this NFA to a DFA. It guesses where the final ab or ba begins.", Answer = AnswerKind.Dfa, Source = "Class example",
            Given = () => EpsilonNfa.FromRegex(RegexParser.Parse("(a+b)*(ab+ba)")).ToAutomaton("ab") },
        new() { Id = "eps-bab-aba", Title = "Starts with bab or ends with aba", Difficulty = Difficulty.Intermediate, Lesson = "L5", Statement = "Convert the NFA with e-moves for L = { w | w starts with bab or ends with aba } to a DFA.", Answer = AnswerKind.Dfa, Source = "Midterm review",
            Given = StartsBabOrEndsAba },
        new() { Id = "eps-thompson", Title = "Thompson NFA for (a + b)*ab", Difficulty = Difficulty.Advanced, Lesson = "L5", Statement = "This NFA with e-moves comes from Thompson's construction for (a+b)*ab. Convert it to a DFA.", Answer = AnswerKind.Dfa, Source = "Class example",
            Given = () => EpsilonNfa.FromRegex(RegexParser.Parse("(a+b)*ab")).ToAutomaton("ab") },

        // L6: DFA to regular expression.
        new() { Id = "elim-bba", Title = "Contains bba", Difficulty = Difficulty.Beginner, Lesson = "L6", Statement = "Find a regular expression for the language of this DFA (w contains bba).", Answer = AnswerKind.Regex, Source = "Quiz 2",
            Given = () => Rule(C(ConditionKind.Contains, "bba")).ToDfa().ToAutomaton(), ModelAnswer = "(a+b)*bba(a+b)*" },
        new() { Id = "elim-len-3", Title = "Length divisible by 3", Difficulty = Difficulty.Intermediate, Lesson = "L6", Statement = "Find a regular expression for the language of this DFA (|w| divisible by 3).", Answer = AnswerKind.Regex, Source = "Quiz 2",
            Given = () => Rule(C(ConditionKind.LengthDivisibleBy, count: 3)).ToDfa().ToAutomaton(), ModelAnswer = "((a+b)(a+b)(a+b))*" },
        new() { Id = "elim-odd-b", Title = "Odd number of b's", Difficulty = Difficulty.Intermediate, Lesson = "L6", Statement = "Find a regular expression for the language of this DFA.", Answer = AnswerKind.Regex, Source = "Class example",
            Given = () => Rule(C(ConditionKind.OddCount, "b")).ToDfa().ToAutomaton(), ModelAnswer = "a*b(a+ba*b)*" },

        // L7: regular expression to NFA.
        new() { Id = "thompson-aa-bb", Title = "aa(a + b)*bb", Difficulty = Difficulty.Beginner, Lesson = "L7", Statement = "Build an NFA for the regular expression aa(a+b)*bb.", Answer = AnswerKind.Nfa, Source = "Quiz 1", GivenRegex = "aa(a+b)*bb" },
        new() { Id = "thompson-aa-or-bb", Title = "(a + b)*(aa + bb)(a + b)*", Difficulty = Difficulty.Intermediate, Lesson = "L7", Statement = "Build an NFA for the regular expression (a+b)*(aa+bb)(a+b)*.", Answer = AnswerKind.Nfa, Source = "Quiz 1", GivenRegex = "(a+b)*(aa+bb)(a+b)*" },
        new() { Id = "thompson-b3", Title = "a*(ba*ba*ba*)*", Difficulty = Difficulty.Advanced, Lesson = "L7", Statement = "Build an NFA for the regular expression a*(ba*ba*ba*)*.", Answer = AnswerKind.Nfa, Source = "Old exam", GivenRegex = "a*(ba*ba*ba*)*" },

        // L8: closure properties.
        new() { Id = "prop-union", Title = "Union", Difficulty = Difficulty.Beginner, Lesson = "L8", Statement = "L₁ = { w | w starts with ab }, L₂ = { w | w ends with ba }. Build an NFA for L₁ + L₂ (union).", Answer = AnswerKind.Nfa, Source = "Class example",
            Rule = Either(C(ConditionKind.StartsWith, "ab"), C(ConditionKind.EndsWith, "ba")) },
        new() { Id = "prop-intersection", Title = "Intersection", Difficulty = Difficulty.Intermediate, Lesson = "L8", Statement = "L₁ = { w | w contains aa }, L₂ = { w | |w| is even }. Build a DFA for L₁ ∩ L₂ with the product construction.", Answer = AnswerKind.Dfa, Source = "Class example",
            Rule = Rule(C(ConditionKind.Contains, "aa"), C(ConditionKind.LengthEven)) },
        new() { Id = "prop-complement", Title = "Complement", Difficulty = Difficulty.Intermediate, Lesson = "L8", Statement = "Build a DFA for the complement of L = { w | w contains aba }.", Answer = AnswerKind.Dfa, Source = "Previous midterm",
            Rule = Rule(C(ConditionKind.NotContains, "aba")) },
        new() { Id = "prop-concat", Title = "Concatenation", Difficulty = Difficulty.Intermediate, Lesson = "L8", Statement = "L₁ = { w | w starts with a }, L₂ = { w | w has an odd number of b's }. Build an NFA for the concatenation L₁L₂.", Answer = AnswerKind.Nfa, Source = "Class example",
            Rule = new LanguageRule([new ConditionGroup([C(ConditionKind.StartsWith, "a")]), new ConditionGroup([C(ConditionKind.OddCount, "b")])], [LanguageJoin.Concat]) },
        new() { Id = "prop-star", Title = "Kleene star", Difficulty = Difficulty.Beginner, Lesson = "L8", Statement = "Build an NFA for the Kleene star (ab + b)*.", Answer = AnswerKind.Nfa, Source = "Class example", GivenRegex = "(ab+b)*" },

        // L9: applications.
        new() { Id = "app-div-3", Title = "Binary numbers divisible by 3", Difficulty = Difficulty.Intermediate, Lesson = "L9", Statement = "A binary number w ∈ {0, 1}* is read from its most significant bit. Build a DFA that accepts the numbers divisible by 3 (take e as 0).", Answer = AnswerKind.Dfa, Alphabet = "01", Source = "Class example",
            Member = w => w.Aggregate(0, (r, c) => (r * 2 + (c - '0')) % 3) == 0 },
        new() { Id = "app-parity", Title = "Parity checker", Difficulty = Difficulty.Beginner, Lesson = "L9", Statement = "A parity checker reads a message w ∈ {0, 1}*. Build a DFA that accepts when w has an even number of 1s.", Answer = AnswerKind.Dfa, Alphabet = "01", Source = "Class example",
            Member = w => w.Count(c => c == '1') % 2 == 0 },
        new() { Id = "app-detector", Title = "Sequence detector for 101", Difficulty = Difficulty.Beginner, Lesson = "L9", Statement = "A sequence detector raises its output after the input ends in 101. Build a DFA over {0, 1} for the strings that end in 101.", Answer = AnswerKind.Dfa, Alphabet = "01", Source = "Class example",
            Member = w => w.EndsWith("101", StringComparison.Ordinal) },

        // L10: the pumping theorem (written answers).
        new() { Id = "pump-anbn", Title = "aⁿbⁿ is not regular", Difficulty = Difficulty.Intermediate, Lesson = "L10", Statement = "Use the pumping theorem to show that L = { aⁿbⁿ | n ≥ 0 } is not regular.", Answer = AnswerKind.Text, Source = "Class example",
            Member = w => w.Length % 2 == 0 && w == new string('a', w.Length / 2) + new string('b', w.Length / 2),
            ModelAnswer = "Suppose L is regular with pumping length p. Take w = aᵖbᵖ ∈ L, |w| ≥ p. Any split w = xyz with |xy| ≤ p and |y| ≥ 1 has y = aᵏ, k ≥ 1. Then xy²z = aᵖ⁺ᵏbᵖ has more a's than b's, so it is not in L. This contradicts the theorem, so L is not regular." },
        new() { Id = "pump-palindrome", Title = "wwᴿ is not regular", Difficulty = Difficulty.Advanced, Lesson = "L10", Statement = "Use the pumping theorem to show that L = { wwᴿ | w ∈ {a, b}* } is not regular.", Answer = AnswerKind.Text, Source = "Prefinal review",
            Member = w => w.Length % 2 == 0 && w.SequenceEqual(w.Reverse()),
            ModelAnswer = "Suppose L is regular with pumping length p. Take w = aᵖbbaᵖ ∈ L. Since |xy| ≤ p, y = aᵏ with k ≥ 1. Pumping down gives xz = aᵖ⁻ᵏbbaᵖ, which is not a palindrome, so xz ∉ L. Contradiction." },
        new() { Id = "pump-equal", Title = "Equal a's and b's is not regular", Difficulty = Difficulty.Advanced, Lesson = "L10", Statement = "Use the pumping theorem to show that L = { w | w has as many a's as b's } is not regular.", Answer = AnswerKind.Text, Source = "Class example",
            Member = w => Count(w, 'a') == Count(w, 'b'),
            ModelAnswer = "Suppose L is regular with pumping length p. Take w = aᵖbᵖ ∈ L. With |xy| ≤ p, y = aᵏ, k ≥ 1, and xy²z = aᵖ⁺ᵏbᵖ has more a's than b's. So L is not regular." },

        // L11: context-free grammars (prefinal review).
        new() { Id = "cfg-anbn", Title = "aⁿbⁿ", Difficulty = Difficulty.Beginner, Lesson = "L11", Statement = "L = { aⁿbⁿ | n ≥ 0 }. Give a context-free grammar for L.", Answer = AnswerKind.Grammar, Source = "Prefinal review",
            Member = w => w.Length % 2 == 0 && w == new string('a', w.Length / 2) + new string('b', w.Length / 2), ModelAnswer = "S → aSb | e" },
        new() { Id = "cfg-anbmcmdn", Title = "aⁿbᵐcᵐdⁿ", Difficulty = Difficulty.Intermediate, Lesson = "L11", Statement = "L = { aⁿbᵐcᵐdⁿ | n, m ≥ 0 } over {a, b, c, d}. Give a context-free grammar for L.", Answer = AnswerKind.Grammar, Alphabet = "abcd", Source = "Prefinal review",
            Member = w => Nested(w, 'a', 'b', 'c', 'd'), ModelAnswer = "S → aSd | A\nA → bAc | e" },
        new() { Id = "cfg-ancmdmbn", Title = "aⁿcᵐdᵐbⁿ", Difficulty = Difficulty.Intermediate, Lesson = "L11", Statement = "L = { aⁿcᵐdᵐbⁿ | n, m ≥ 0 } over {a, b, c, d}. Give a context-free grammar for L.", Answer = AnswerKind.Grammar, Alphabet = "abcd", Source = "Prefinal review",
            Member = w => Nested(w, 'a', 'c', 'd', 'b'), ModelAnswer = "S → aSb | A\nA → cAd | e" },
        new() { Id = "cfg-twice", Title = "Twice as many a's as b's", Difficulty = Difficulty.Advanced, Lesson = "L11", Statement = "L = { w ∈ {a, b}* | w has twice as many a's as b's }. Give a context-free grammar for L.", Answer = AnswerKind.Grammar, Source = "Prefinal review",
            Member = w => Count(w, 'a') == 2 * Count(w, 'b'), ModelAnswer = "S → SS | aSaSbS | aSbSaS | bSaSaS | e" },
        new() { Id = "cfg-palindrome", Title = "Palindromes", Difficulty = Difficulty.Intermediate, Lesson = "L11", Statement = "L = { w ∈ {a, b}* | w = wᴿ } (palindromes). Give a context-free grammar for L.", Answer = AnswerKind.Grammar, Source = "Prefinal review",
            Member = w => w.SequenceEqual(w.Reverse()), ModelAnswer = "S → aSa | bSb | a | b | e" },
        new() { Id = "cfg-aaa-bbb", Title = "Starts and ends with aaa, contains bbb", Difficulty = Difficulty.Beginner, Lesson = "L11", Statement = Set("w starts and ends with aaa and contains bbb") + ". Give a context-free grammar for L.", Answer = AnswerKind.Grammar, Source = "Prefinal review",
            Rule = Rule(C(ConditionKind.StartsWith, "aaa"), C(ConditionKind.EndsWith, "aaa"), C(ConditionKind.Contains, "bbb")), ModelAnswer = "S → aaaAbbbAaaa\nA → aA | bA | e" },

        // L12: regular grammars.
        new() { Id = "rg-aaa-bbb", Title = "Starts and ends with aaa, contains bbb", Difficulty = Difficulty.Intermediate, Lesson = "L12", Statement = Set("w starts and ends with aaa and contains bbb") + ". Give a regular grammar for L.", Answer = AnswerKind.RegularGrammar, Source = "Prefinal review",
            Rule = Rule(C(ConditionKind.StartsWith, "aaa"), C(ConditionKind.EndsWith, "aaa"), C(ConditionKind.Contains, "bbb")) },
        new() { Id = "rg-not-baba", Title = "Does not end with baba", Difficulty = Difficulty.Intermediate, Lesson = "L12", Statement = Set("w does not end with baba") + ". Give a regular grammar for L.", Answer = AnswerKind.RegularGrammar, Source = "Prefinal review",
            Rule = Rule(C(ConditionKind.NotEndsWith, "baba")) },
        new() { Id = "rg-not-bbaa", Title = "Does not contain bbaa", Difficulty = Difficulty.Intermediate, Lesson = "L12", Statement = Set("w does not contain bbaa") + ". Give a regular grammar for L.", Answer = AnswerKind.RegularGrammar, Source = "Prefinal review",
            Rule = Rule(C(ConditionKind.NotContains, "bbaa")) },
        new() { Id = "rg-bb-aaa", Title = "Starts and ends with bb, contains aaa", Difficulty = Difficulty.Intermediate, Lesson = "L12", Statement = Set("w starts and ends with bb and contains aaa") + ". Give a regular grammar for L.", Answer = AnswerKind.RegularGrammar, Source = "Prefinal review",
            Rule = Rule(C(ConditionKind.StartsWith, "bb"), C(ConditionKind.EndsWith, "bb"), C(ConditionKind.Contains, "aaa")) },

        // L13: pushdown automata.
        new() { Id = "pda-anbn", Title = "aⁿbⁿ", Difficulty = Difficulty.Beginner, Lesson = "L13", Statement = "L = { aⁿbⁿ | n ≥ 0 }. Build a PDA for L.", Answer = AnswerKind.Pda, Source = "Prefinal review",
            Member = w => w.Length % 2 == 0 && w == new string('a', w.Length / 2) + new string('b', w.Length / 2), ModelAnswer = "S → aSb | e" },
        new() { Id = "pda-ancmdmbn", Title = "aⁿcᵐdᵐbⁿ", Difficulty = Difficulty.Intermediate, Lesson = "L13", Statement = "L = { aⁿcᵐdᵐbⁿ | n, m ≥ 0 } over {a, b, c, d}. Build a PDA for L.", Answer = AnswerKind.Pda, Alphabet = "abcd", Source = "Prefinal review",
            Member = w => Nested(w, 'a', 'c', 'd', 'b'), ModelAnswer = "S → aSb | A\nA → cAd | e" },
        new() { Id = "pda-equal", Title = "Equal a's and b's", Difficulty = Difficulty.Advanced, Lesson = "L13", Statement = "L = { w ∈ {a, b}* | w has as many a's as b's }. Build a PDA for L.", Answer = AnswerKind.Pda, Source = "Prefinal review",
            Member = w => Count(w, 'a') == Count(w, 'b'), ModelAnswer = "S → aSbS | bSaS | e" },
        new() { Id = "pda-wwr", Title = "wwᴿ", Difficulty = Difficulty.Advanced, Lesson = "L13", Statement = "L = { wwᴿ | w ∈ {a, b}* }. Build a PDA for L.", Answer = AnswerKind.Pda, Source = "Prefinal review",
            Member = w => w.Length % 2 == 0 && w.SequenceEqual(w.Reverse()), ModelAnswer = "S → aSa | bSb | e" },
        new() { Id = "pda-not-baba", Title = "Does not end with baba", Difficulty = Difficulty.Intermediate, Lesson = "L13", Statement = Set("w does not end with baba") + ". Build a PDA (start from a DFA).", Answer = AnswerKind.Pda, Source = "Prefinal review",
            Rule = Rule(C(ConditionKind.NotEndsWith, "baba")) },

        // L14: Turing machines in the class notation.
        new() { Id = "tm-starts-aaa", Title = "Starts with aaa", Difficulty = Difficulty.Beginner, Lesson = "L14", Statement = Set("w starts with aaa") + ". Build a Turing machine that leaves Y or N.", Answer = AnswerKind.Turing, Source = "Turing machine notes",
            Rule = Rule(C(ConditionKind.StartsWith, "aaa")) },
        new() { Id = "tm-contains-aaa", Title = "Contains aaa", Difficulty = Difficulty.Intermediate, Lesson = "L14", Statement = Set("w contains aaa") + ". Build a Turing machine that leaves Y or N.", Answer = AnswerKind.Turing, Source = "Turing machine notes",
            Rule = Rule(C(ConditionKind.Contains, "aaa")) },
        new() { Id = "tm-ends-aaa", Title = "Ends with aaa", Difficulty = Difficulty.Intermediate, Lesson = "L14", Statement = Set("w ends with aaa") + ". Build a Turing machine that leaves Y or N.", Answer = AnswerKind.Turing, Source = "Turing machine notes",
            Rule = Rule(C(ConditionKind.EndsWith, "aaa")) },
        new() { Id = "tm-not-bbba", Title = "Does not contain bbba", Difficulty = Difficulty.Intermediate, Lesson = "L14", Statement = Set("w does not contain bbba") + ". Build a Turing machine that leaves Y or N.", Answer = AnswerKind.Turing, Source = "Turing machine notes",
            Rule = Rule(C(ConditionKind.NotContains, "bbba")) },
        new() { Id = "tm-len-4", Title = "Length divisible by 4", Difficulty = Difficulty.Beginner, Lesson = "L14", Statement = Set("|w| is divisible by 4") + ". Build a Turing machine that leaves Y or N.", Answer = AnswerKind.Turing, Source = "Class example",
            Rule = Rule(C(ConditionKind.LengthDivisibleBy, count: 4)) },
        new() { Id = "tm-starts-ends-bbb", Title = "Starts and ends with bbb", Difficulty = Difficulty.Intermediate, Lesson = "L14",
            Statement = Set("w starts and ends with bbb") + ". Build a Turing machine that leaves Y or N.", Answer = AnswerKind.Turing, Source = "Turing machine notes",
            Rule = Rule(C(ConditionKind.StartsWith, "bbb"), C(ConditionKind.EndsWith, "bbb")) },
        new() { Id = "tm-aba-star", Title = "a*b*a*", Difficulty = Difficulty.Intermediate, Lesson = "L14",
            Statement = "Build a Turing machine that decides L(a*b*a*) and leaves Y or N.", Answer = AnswerKind.Turing, Source = "Turing machine notes",
            GivenRegex = "a*b*a*" },
        new() { Id = "tm-aaa-or-bbb", Title = "Contains aaa or bbb (union)", Difficulty = Difficulty.Advanced, Lesson = "L14",
            Statement = Set("w contains aaa or bbb") + ". A union of two languages: build a Turing machine that leaves Y or N.", Answer = AnswerKind.Turing, Source = "Turing machine notes",
            Rule = Rule(new Condition(ConditionKind.Contains, ["aaa", "bbb"])) },
        new() { Id = "tm-starts-a-ends-b", Title = "Starts with a and ends with b (intersection)", Difficulty = Difficulty.Intermediate, Lesson = "L14",
            Statement = Set("w starts with a and ends with b") + ". An intersection of two languages: build a Turing machine that leaves Y or N.", Answer = AnswerKind.Turing, Source = "Class example",
            Rule = Rule(C(ConditionKind.StartsWith, "a"), C(ConditionKind.EndsWith, "b")) },
        new() { Id = "tm-not-aba", Title = "Does not contain aba (complement)", Difficulty = Difficulty.Intermediate, Lesson = "L14",
            Statement = Set("w does not contain aba") + ". The complement of contains aba: build a Turing machine that leaves Y or N.", Answer = AnswerKind.Turing, Source = "Turing machine notes",
            Rule = Rule(C(ConditionKind.NotContains, "aba")) },
        new() { Id = "tm-anbn", Title = "aⁿbⁿ (not regular)", Difficulty = Difficulty.Advanced, Lesson = "L14",
            Statement = "L = { aⁿbⁿ | n ≥ 0 } is not regular, so no DFA works. Build a Turing machine that leaves Y or N by erasing an a from the front and a b from the back until nothing is left.", Answer = AnswerKind.Turing, Source = "Turing machine notes",
            Member = w => w.Length % 2 == 0 && w == new string('a', w.Length / 2) + new string('b', w.Length / 2),
            Model = MatchedPairs },
        new() { Id = "tm-unary-add", Title = "Unary addition", Difficulty = Difficulty.Advanced, Lesson = "L14", Alphabet = "I+",
            Statement = "Numbers are written in unary with I: 3 is III. On input Iⁿ+Iᵐ, build a Turing machine that halts with Iⁿ⁺ᵐ on the tape, so III+II becomes IIIII.", Answer = AnswerKind.Turing, Source = "Class example",
            Output = UnarySum, Model = UnaryAdder }
    ];

    /// <summary>The sum for an input Iⁿ+Iᵐ, or null for any other input, which the machine need not handle.</summary>
    private static string? UnarySum(string w)
    {
        var plus = w.IndexOf('+');
        if (plus < 0 || w.LastIndexOf('+') != plus || w.Any(c => c is not ('I' or '+'))) return null;
        return new string('I', w.Length - 1);
    }

    private static Automaton Schema(string name, string alphabet, params (string Name, string Machine, double X, double Y)[] nodes)
    {
        var m = new Automaton { Kind = MachineKind.Turing, IsMachineSchema = true, Name = name, Alphabet = alphabet.ToList() };
        for (var i = 0; i < nodes.Length; i++)
        {
            m.States.Add(new StateNode { Name = nodes[i].Name, Machine = nodes[i].Machine, X = nodes[i].X, Y = nodes[i].Y, IsInitial = i == 0 });
        }
        return m;
    }

    private static void Arrow(Automaton m, string from, string read, string to) =>
        m.Transitions.Add(new TransitionRule { From = from, To = to, Read = read });

    /// <summary>
    /// aⁿbⁿ in the class notation: erase the first a, run to the end and step back onto the last
    /// symbol, erase it if it is b, then return to the start. An empty tape means every a was matched.
    /// </summary>
    private static Automaton MatchedPairs()
    {
        var m = Schema("Model Turing machine for aⁿbⁿ", "ab",
            ("start", "L# R", 120, 200), ("front", "# R# L", 330, 120), ("back", "# L# R", 330, 300), ("yes", "E Y R", 560, 200), ("no", "E N R", 120, 380));
        foreach (var node in new[] { "start", "back" })
        {
            Arrow(m, node, "a", "front");
            Arrow(m, node, "b", "no");
            Arrow(m, node, "#", "yes");
        }
        Arrow(m, "front", "b", "back");
        Arrow(m, "front", "a,#", "no");
        return m;
    }

    /// <summary>Unary addition: run right to the +, write I over it, then erase the last I.</summary>
    private static Automaton UnaryAdder()
    {
        var m = Schema("Model Turing machine for unary addition", "I+",
            ("start", "L#", 120, 200), ("scan", "R", 300, 200), ("join", "I R# L #", 520, 200));
        Arrow(m, "start", "", "scan");
        Arrow(m, "scan", "I", "scan");
        Arrow(m, "scan", "+", "join");
        return m;
    }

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
