using ProfAlan.Domain.Automata;
using ProfAlan.Domain.Languages;
using ProfAlan.Domain.Regular;

namespace ProfAlan.Domain.Problems;

/// <summary>The fourteen lessons and their practice questions, ten per lesson, based on the midterm and prefinal review notes.</summary>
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
        new() { Id = "re-not-start-bbb", Title = "Does not start with bbb", Difficulty = Difficulty.Intermediate, Lesson = "L1", Statement = Set("w does not start with bbb"), Answer = AnswerKind.Regex, Source = "Old exam",
            Rule = Rule(C(ConditionKind.NotStartsWith, "bbb")), ModelAnswer = "e + b + bb + (a + ba + bba)(a+b)*" },
        new() { Id = "re-4-a", Title = "At least four a's", Difficulty = Difficulty.Beginner, Lesson = "L1", Statement = Set("w contains at least 4 occurrences of a"), Answer = AnswerKind.Regex, Source = "Previous midterm",
            Rule = Rule(C(ConditionKind.AtLeast, "a", 4)), ModelAnswer = "(a+b)*a(a+b)*a(a+b)*a(a+b)*a(a+b)*" },
        new() { Id = "re-ba-ab-aaa", Title = "Starts with ba, ends with ab, contains aaa", Difficulty = Difficulty.Advanced, Lesson = "L1", Statement = Set("w starts with ba, ends with ab, and contains aaa"), Answer = AnswerKind.Regex, Source = "Previous midterm",
            Rule = Rule(C(ConditionKind.StartsWith, "ba"), C(ConditionKind.EndsWith, "ab"), C(ConditionKind.Contains, "aaa")), ModelAnswer = "ba(a+b)*aaa(a+b)*ab + baaa(a+b)*ab + ba(a+b)*aaab + baaab" },
        new() { Id = "re-not-aba", Title = "Does not contain aba", Difficulty = Difficulty.Advanced, Lesson = "L1", Statement = Set("w does not contain aba"), Answer = AnswerKind.Regex, Source = "Previous midterm",
            Rule = Rule(C(ConditionKind.NotContains, "aba")), ModelAnswer = "b*(aa*bbb*)*(e + aa* + aa*b)" },

        // L2: identify the DFA from the language (Quiz 2).
        new() { Id = "dfa-start-aab", Title = "Starts with aab", Difficulty = Difficulty.Beginner, Lesson = "L2", Statement = Set("w starts with aab"), Answer = AnswerKind.Dfa, Source = "Quiz 2", Rule = Rule(C(ConditionKind.StartsWith, "aab")) },
        new() { Id = "dfa-bba", Title = "Contains bba", Difficulty = Difficulty.Beginner, Lesson = "L2", Statement = Set("w contains bba as a substring"), Answer = AnswerKind.Dfa, Source = "Quiz 2", Rule = Rule(C(ConditionKind.Contains, "bba")) },
        new() { Id = "dfa-end-aab", Title = "Ends in aab", Difficulty = Difficulty.Intermediate, Lesson = "L2", Statement = Set("w ends in aab"), Answer = AnswerKind.Dfa, Source = "Quiz 2", Rule = Rule(C(ConditionKind.EndsWith, "aab")) },
        new() { Id = "dfa-len-3", Title = "Length divisible by 3", Difficulty = Difficulty.Beginner, Lesson = "L2", Statement = Set("|w| is divisible by 3"), Answer = AnswerKind.Dfa, Source = "Quiz 2", Rule = Rule(C(ConditionKind.LengthDivisibleBy, count: 3)) },
        new() { Id = "dfa-not-aaa", Title = "Does not contain aaa", Difficulty = Difficulty.Intermediate, Lesson = "L2", Statement = Set("w does not contain aaa as a substring"), Answer = AnswerKind.Dfa, Source = "Quiz 2", Rule = Rule(C(ConditionKind.NotContains, "aaa")) },
        new() { Id = "dfa-not-bbba", Title = "Does not contain bbba", Difficulty = Difficulty.Intermediate, Lesson = "L2", Statement = Set("w does not contain bbba as a substring"), Answer = AnswerKind.Dfa, Source = "Class example", Rule = Rule(C(ConditionKind.NotContains, "bbba")) },
        new() { Id = "dfa-even-a", Title = "Even number of a's", Difficulty = Difficulty.Beginner, Lesson = "L2", Statement = Set("w has an even number of a's"), Answer = AnswerKind.Dfa, Source = "Practice set", Rule = Rule(C(ConditionKind.EvenCount, "a")) },
        new() { Id = "dfa-a-then-b", Title = "Starts with a, ends with b", Difficulty = Difficulty.Beginner, Lesson = "L2", Statement = Set("w starts with a and ends with b"), Answer = AnswerKind.Dfa, Source = "Practice set", Rule = Rule(C(ConditionKind.StartsWith, "a"), C(ConditionKind.EndsWith, "b")) },
        new() { Id = "dfa-at-most-2-b", Title = "At most two b's", Difficulty = Difficulty.Intermediate, Lesson = "L2", Statement = Set("w has at most two b's"), Answer = AnswerKind.Dfa, Source = "Practice set", Rule = Rule(C(ConditionKind.AtMost, "b", 2)) },
        new() { Id = "dfa-not-end-bb", Title = "Does not end with bb", Difficulty = Difficulty.Intermediate, Lesson = "L2", Statement = Set("w does not end with bb"), Answer = AnswerKind.Dfa, Source = "Practice set", Rule = Rule(C(ConditionKind.NotEndsWith, "bb")) },

        // L3: identify the NFA from the language.
        new() { Id = "nfa-bbaa", Title = "Contains bbaa", Difficulty = Difficulty.Beginner, Lesson = "L3", Statement = Set("w contains bbaa as a substring"), Answer = AnswerKind.Nfa, Source = "Midterm review", Rule = Rule(C(ConditionKind.Contains, "bbaa")) },
        new() { Id = "nfa-abba", Title = "Starts with abba", Difficulty = Difficulty.Beginner, Lesson = "L3", Statement = Set("w starts with abba"), Answer = AnswerKind.Nfa, Source = "Midterm review", Rule = Rule(C(ConditionKind.StartsWith, "abba")) },
        new() { Id = "nfa-baab", Title = "Ends with baab", Difficulty = Difficulty.Beginner, Lesson = "L3", Statement = Set("w ends with baab"), Answer = AnswerKind.Nfa, Source = "Midterm review", Rule = Rule(C(ConditionKind.EndsWith, "baab")) },
        new() { Id = "nfa-bab-or-aba", Title = "Starts with bab or ends with aba", Difficulty = Difficulty.Intermediate, Lesson = "L3", Statement = Set("w starts with bab or ends with aba"), Answer = AnswerKind.Nfa, Source = "Midterm review",
            Rule = Either(C(ConditionKind.StartsWith, "bab"), C(ConditionKind.EndsWith, "aba")) },
        new() { Id = "nfa-not-aabb", Title = "Does not contain aabb", Difficulty = Difficulty.Intermediate, Lesson = "L3", Statement = Set("w does not contain aabb as a substring"), Answer = AnswerKind.Nfa, Source = "Midterm review", Rule = Rule(C(ConditionKind.NotContains, "aabb")) },
        new() { Id = "nfa-bba-abb", Title = "Contains both bba and abb", Difficulty = Difficulty.Advanced, Lesson = "L3", Statement = Set("w contains both bba and abb"), Answer = AnswerKind.Nfa, Source = "Old exam",
            Rule = Rule(C(ConditionKind.Contains, "bba"), C(ConditionKind.Contains, "abb")) },
        new() { Id = "nfa-ab-or-ba", Title = "Ends with ab or ba", Difficulty = Difficulty.Beginner, Lesson = "L3", Statement = Set("w ends with ab or ba"), Answer = AnswerKind.Nfa, Source = "Practice set", Rule = Either(C(ConditionKind.EndsWith, "ab"), C(ConditionKind.EndsWith, "ba")) },
        new() { Id = "nfa-aab-or-bba", Title = "Contains aab or bba", Difficulty = Difficulty.Beginner, Lesson = "L3", Statement = Set("w contains aab or bba"), Answer = AnswerKind.Nfa, Source = "Practice set", Rule = Rule(new Condition(ConditionKind.Contains, ["aab", "bba"])) },
        new() { Id = "nfa-ab-bb", Title = "Starts with ab, contains bb", Difficulty = Difficulty.Intermediate, Lesson = "L3", Statement = Set("w starts with ab and contains bb"), Answer = AnswerKind.Nfa, Source = "Practice set", Rule = Rule(C(ConditionKind.StartsWith, "ab"), C(ConditionKind.Contains, "bb")) },
        new() { Id = "nfa-third-last-a", Title = "Third symbol from the end is a", Difficulty = Difficulty.Advanced, Lesson = "L3", Statement = Set("the third symbol from the end of w is a"), Answer = AnswerKind.Nfa, Source = "Practice set", Member = w => w.Length >= 3 && w[^3] == 'a' },

        // L4 and L5: convert the given NFA to a DFA.
        new() { Id = "subset-baab", Title = "Ends with baab", Difficulty = Difficulty.Beginner, Lesson = "L4", Statement = "Convert the NFA for L = { w | w ends with baab } to an equivalent DFA.", Answer = AnswerKind.Dfa, Source = "Midterm review",
            Given = () => PatternMachines.Nfa(new PatternLanguage(PatternRelation.EndsWith, "baab", false)) },
        new() { Id = "subset-bbaa", Title = "Contains bbaa", Difficulty = Difficulty.Intermediate, Lesson = "L4", Statement = "Convert the NFA for L = { w | w contains bbaa } to an equivalent DFA.", Answer = AnswerKind.Dfa, Source = "Midterm review",
            Given = () => PatternMachines.Nfa(new PatternLanguage(PatternRelation.Contains, "bbaa", false)) },
        new() { Id = "subset-ab-ba", Title = "Ends with ab or ba", Difficulty = Difficulty.Intermediate, Lesson = "L4", Statement = "Convert this NFA to a DFA. It guesses where the final ab or ba begins.", Answer = AnswerKind.Dfa, Source = "Class example",
            Given = () => EpsilonNfa.FromRegex(RegexParser.Parse("(a+b)*(ab+ba)")).ToAutomaton("ab") },
        new() { Id = "subset-contains-bb", Title = "Contains bb", Difficulty = Difficulty.Beginner, Lesson = "L4", Statement = "Convert this NFA for L = { w | w contains bb } to an equivalent DFA.", Answer = AnswerKind.Dfa, Source = "Practice set",
            Given = () => Nfa("NFA for contains bb", "q0", ["q2"], ("q0", "a", "q0"), ("q0", "b", "q0"), ("q0", "b", "q1"), ("q1", "b", "q2"), ("q2", "a", "q2"), ("q2", "b", "q2")) },
        new() { Id = "subset-ends-bb", Title = "Ends with bb", Difficulty = Difficulty.Beginner, Lesson = "L4", Statement = "Convert this NFA for L = { w | w ends with bb } to an equivalent DFA.", Answer = AnswerKind.Dfa, Source = "Practice set",
            Given = () => Nfa("NFA for ends with bb", "q0", ["q2"], ("q0", "a", "q0"), ("q0", "b", "q0"), ("q0", "b", "q1"), ("q1", "b", "q2")) },
        new() { Id = "subset-second-b", Title = "Second symbol is b", Difficulty = Difficulty.Beginner, Lesson = "L4", Statement = "Convert this NFA for L = { w | the second symbol of w is b } to an equivalent DFA.", Answer = AnswerKind.Dfa, Source = "Practice set",
            Given = () => Nfa("NFA for second symbol b", "q0", ["q2"], ("q0", "a", "q1"), ("q0", "b", "q1"), ("q1", "b", "q2"), ("q2", "a", "q2"), ("q2", "b", "q2")) },
        new() { Id = "subset-starts-ab", Title = "Starts with ab", Difficulty = Difficulty.Beginner, Lesson = "L4", Statement = "Convert the NFA for L = { w | w starts with ab } to an equivalent DFA.", Answer = AnswerKind.Dfa, Source = "Practice set",
            Given = () => PatternMachines.Nfa(new PatternLanguage(PatternRelation.StartsWith, "ab", false)) },
        new() { Id = "subset-ends-aba", Title = "Ends with aba", Difficulty = Difficulty.Intermediate, Lesson = "L4", Statement = "Convert the NFA for L = { w | w ends with aba } to an equivalent DFA.", Answer = AnswerKind.Dfa, Source = "Practice set",
            Given = () => PatternMachines.Nfa(new PatternLanguage(PatternRelation.EndsWith, "aba", false)) },
        new() { Id = "subset-contains-abb", Title = "Contains abb", Difficulty = Difficulty.Intermediate, Lesson = "L4", Statement = "Convert the NFA for L = { w | w contains abb } to an equivalent DFA.", Answer = AnswerKind.Dfa, Source = "Practice set",
            Given = () => PatternMachines.Nfa(new PatternLanguage(PatternRelation.Contains, "abb", false)) },
        new() { Id = "subset-third-last-a", Title = "Third symbol from the end is a", Difficulty = Difficulty.Advanced, Lesson = "L4", Statement = "Convert this NFA for L = { w | the third symbol from the end of w is a } to an equivalent DFA.", Answer = AnswerKind.Dfa, Source = "Practice set",
            Given = () => Nfa("NFA for third from the end a", "q0", ["q3"], ("q0", "a", "q0"), ("q0", "b", "q0"), ("q0", "a", "q1"), ("q1", "a", "q2"), ("q1", "b", "q2"), ("q2", "a", "q3"), ("q2", "b", "q3")) },
        new() { Id = "eps-bab-aba", Title = "Starts with bab or ends with aba", Difficulty = Difficulty.Intermediate, Lesson = "L5", Statement = "Convert the NFA with e-moves for L = { w | w starts with bab or ends with aba } to a DFA.", Answer = AnswerKind.Dfa, Source = "Midterm review",
            Given = StartsBabOrEndsAba },
        new() { Id = "eps-thompson", Title = "Thompson NFA for (a + b)*ab", Difficulty = Difficulty.Advanced, Lesson = "L5", Statement = "This NFA with e-moves comes from Thompson's construction for (a+b)*ab. Convert it to a DFA.", Answer = AnswerKind.Dfa, Source = "Class example",
            Given = () => EpsilonNfa.FromRegex(RegexParser.Parse("(a+b)*ab")).ToAutomaton("ab") },
        new() { Id = "eps-a-star-b-star", Title = "a*b* with one e-move", Difficulty = Difficulty.Beginner, Lesson = "L5", Statement = "This NFA with e-moves accepts a*b*: q0 reads a, then an e-move goes to q1, which reads b. Convert it to a DFA.", Answer = AnswerKind.Dfa, Source = "Practice set",
            Given = () => Nfa("NFA with e-moves for a*b*", "q0", ["q0", "q1"], ("q0", "a", "q0"), ("q0", "", "q1"), ("q1", "b", "q1")) },
        new() { Id = "eps-aa-or-bb", Title = "Starts with aa or ends with bb", Difficulty = Difficulty.Intermediate, Lesson = "L5", Statement = "Convert the NFA with e-moves for L = { w | w starts with aa or ends with bb } to a DFA.", Answer = AnswerKind.Dfa, Source = "Practice set",
            Given = () => Nfa("NFA with e-moves", "q0", ["q2", "q4"], ("q0", "", "q1"), ("q0", "", "q3"), ("q1", "aa", "q2"), ("q2", "a", "q2"), ("q2", "b", "q2"), ("q3", "a", "q3"), ("q3", "b", "q3"), ("q3", "bb", "q4")) },
        new() { Id = "eps-ab-star", Title = "Thompson NFA for (ab)*", Difficulty = Difficulty.Beginner, Lesson = "L5", Statement = "This NFA with e-moves comes from Thompson's construction for (ab)*. Convert it to a DFA.", Answer = AnswerKind.Dfa, Source = "Practice set",
            Given = Thompson("(ab)*") },
        new() { Id = "eps-one-a", Title = "Thompson NFA for b*ab*", Difficulty = Difficulty.Beginner, Lesson = "L5", Statement = "This NFA with e-moves comes from Thompson's construction for b*ab*. Convert it to a DFA.", Answer = AnswerKind.Dfa, Source = "Practice set",
            Given = Thompson("b*ab*") },
        new() { Id = "eps-aa-or-b", Title = "Thompson NFA for (aa + b)*", Difficulty = Difficulty.Intermediate, Lesson = "L5", Statement = "This NFA with e-moves comes from Thompson's construction for (aa+b)*. Convert it to a DFA.", Answer = AnswerKind.Dfa, Source = "Practice set",
            Given = Thompson("(aa+b)*") },
        new() { Id = "eps-a-any-b", Title = "Thompson NFA for a(a + b)*b", Difficulty = Difficulty.Intermediate, Lesson = "L5", Statement = "This NFA with e-moves comes from Thompson's construction for a(a+b)*b. Convert it to a DFA.", Answer = AnswerKind.Dfa, Source = "Practice set",
            Given = Thompson("a(a+b)*b") },
        new() { Id = "eps-abb", Title = "Thompson NFA for (a + b)*abb", Difficulty = Difficulty.Intermediate, Lesson = "L5", Statement = "This NFA with e-moves comes from Thompson's construction for (a+b)*abb. Convert it to a DFA.", Answer = AnswerKind.Dfa, Source = "Practice set",
            Given = Thompson("(a+b)*abb") },
        new() { Id = "eps-ab-ba-star", Title = "Thompson NFA for (ab + ba)*", Difficulty = Difficulty.Advanced, Lesson = "L5", Statement = "This NFA with e-moves comes from Thompson's construction for (ab+ba)*. Convert it to a DFA.", Answer = AnswerKind.Dfa, Source = "Practice set",
            Given = Thompson("(ab+ba)*") },

        // L6: DFA to regular expression.
        new() { Id = "elim-bba", Title = "Contains bba", Difficulty = Difficulty.Beginner, Lesson = "L6", Statement = "Find a regular expression for the language of this DFA (w contains bba).", Answer = AnswerKind.Regex, Source = "Quiz 2",
            Given = () => Rule(C(ConditionKind.Contains, "bba")).ToDfa().ToAutomaton(), ModelAnswer = "(a+b)*bba(a+b)*" },
        new() { Id = "elim-len-3", Title = "Length divisible by 3", Difficulty = Difficulty.Intermediate, Lesson = "L6", Statement = "Find a regular expression for the language of this DFA (|w| divisible by 3).", Answer = AnswerKind.Regex, Source = "Quiz 2",
            Given = () => Rule(C(ConditionKind.LengthDivisibleBy, count: 3)).ToDfa().ToAutomaton(), ModelAnswer = "((a+b)(a+b)(a+b))*" },
        new() { Id = "elim-odd-b", Title = "Odd number of b's", Difficulty = Difficulty.Intermediate, Lesson = "L6", Statement = "Find a regular expression for the language of this DFA.", Answer = AnswerKind.Regex, Source = "Class example",
            Given = () => Rule(C(ConditionKind.OddCount, "b")).ToDfa().ToAutomaton(), ModelAnswer = "a*b(a+ba*b)*" },
        new() { Id = "elim-start-ab", Title = "Starts with ab", Difficulty = Difficulty.Beginner, Lesson = "L6", Statement = "Find a regular expression for the language of this DFA (w starts with ab).", Answer = AnswerKind.Regex, Source = "Practice set",
            Given = () => Rule(C(ConditionKind.StartsWith, "ab")).ToDfa().ToAutomaton(), ModelAnswer = "ab(a+b)*" },
        new() { Id = "elim-end-ba", Title = "Ends with ba", Difficulty = Difficulty.Beginner, Lesson = "L6", Statement = "Find a regular expression for the language of this DFA (w ends with ba).", Answer = AnswerKind.Regex, Source = "Practice set",
            Given = () => Rule(C(ConditionKind.EndsWith, "ba")).ToDfa().ToAutomaton(), ModelAnswer = "(a+b)*ba" },
        new() { Id = "elim-contains-aa", Title = "Contains aa", Difficulty = Difficulty.Beginner, Lesson = "L6", Statement = "Find a regular expression for the language of this DFA (w contains aa).", Answer = AnswerKind.Regex, Source = "Practice set",
            Given = () => Rule(C(ConditionKind.Contains, "aa")).ToDfa().ToAutomaton(), ModelAnswer = "(a+b)*aa(a+b)*" },
        new() { Id = "elim-len-even", Title = "Even length", Difficulty = Difficulty.Beginner, Lesson = "L6", Statement = "Find a regular expression for the language of this DFA (|w| is even).", Answer = AnswerKind.Regex, Source = "Practice set",
            Given = () => Rule(C(ConditionKind.LengthEven)).ToDfa().ToAutomaton(), ModelAnswer = "((a+b)(a+b))*" },
        new() { Id = "elim-even-a", Title = "Even number of a's", Difficulty = Difficulty.Intermediate, Lesson = "L6", Statement = "Find a regular expression for the language of this DFA (w has an even number of a's).", Answer = AnswerKind.Regex, Source = "Practice set",
            Given = () => Rule(C(ConditionKind.EvenCount, "a")).ToDfa().ToAutomaton(), ModelAnswer = "b*(ab*ab*)*" },
        new() { Id = "elim-at-most-1-b", Title = "At most one b", Difficulty = Difficulty.Intermediate, Lesson = "L6", Statement = "Find a regular expression for the language of this DFA (w has at most one b).", Answer = AnswerKind.Regex, Source = "Practice set",
            Given = () => Rule(C(ConditionKind.AtMost, "b", 1)).ToDfa().ToAutomaton(), ModelAnswer = "a*(e+b)a*" },
        new() { Id = "elim-no-bb", Title = "Does not contain bb", Difficulty = Difficulty.Advanced, Lesson = "L6", Statement = "Find a regular expression for the language of this DFA (w does not contain bb).", Answer = AnswerKind.Regex, Source = "Practice set",
            Given = () => Rule(C(ConditionKind.NotContains, "bb")).ToDfa().ToAutomaton(), ModelAnswer = "(a+ba)*(e+b)" },

        // L7: regular expression to NFA.
        new() { Id = "thompson-aa-bb", Title = "aa(a + b)*bb", Difficulty = Difficulty.Beginner, Lesson = "L7", Statement = "Build an NFA for the regular expression aa(a+b)*bb.", Answer = AnswerKind.Nfa, Source = "Quiz 1", GivenRegex = "aa(a+b)*bb" },
        new() { Id = "thompson-aa-or-bb", Title = "(a + b)*(aa + bb)(a + b)*", Difficulty = Difficulty.Intermediate, Lesson = "L7", Statement = "Build an NFA for the regular expression (a+b)*(aa+bb)(a+b)*.", Answer = AnswerKind.Nfa, Source = "Quiz 1", GivenRegex = "(a+b)*(aa+bb)(a+b)*" },
        new() { Id = "thompson-b3", Title = "a*(ba*ba*ba*)*", Difficulty = Difficulty.Advanced, Lesson = "L7", Statement = "Build an NFA for the regular expression a*(ba*ba*ba*)*.", Answer = AnswerKind.Nfa, Source = "Old exam", GivenRegex = "a*(ba*ba*ba*)*" },
        new() { Id = "thompson-aba", Title = "ab*a", Difficulty = Difficulty.Beginner, Lesson = "L7", Statement = "Build an NFA for the regular expression ab*a.", Answer = AnswerKind.Nfa, Source = "Practice set", GivenRegex = "ab*a" },
        new() { Id = "thompson-a-star-b-star", Title = "a*b*", Difficulty = Difficulty.Beginner, Lesson = "L7", Statement = "Build an NFA for the regular expression a*b*.", Answer = AnswerKind.Nfa, Source = "Practice set", GivenRegex = "a*b*" },
        new() { Id = "thompson-abb", Title = "(a + b)*abb", Difficulty = Difficulty.Beginner, Lesson = "L7", Statement = "Build an NFA for the regular expression (a+b)*abb.", Answer = AnswerKind.Nfa, Source = "Practice set", GivenRegex = "(a+b)*abb" },
        new() { Id = "thompson-ab-ba", Title = "(ab + ba)*", Difficulty = Difficulty.Intermediate, Lesson = "L7", Statement = "Build an NFA for the regular expression (ab+ba)*.", Answer = AnswerKind.Nfa, Source = "Practice set", GivenRegex = "(ab+ba)*" },
        new() { Id = "thompson-two-a", Title = "b*ab*ab*", Difficulty = Difficulty.Intermediate, Lesson = "L7", Statement = "Build an NFA for the regular expression b*ab*ab*.", Answer = AnswerKind.Nfa, Source = "Practice set", GivenRegex = "b*ab*ab*" },
        new() { Id = "thompson-aa-bb-star", Title = "(aa)*(bb)*", Difficulty = Difficulty.Intermediate, Lesson = "L7", Statement = "Build an NFA for the regular expression (aa)*(bb)*.", Answer = AnswerKind.Nfa, Source = "Practice set", GivenRegex = "(aa)*(bb)*" },
        new() { Id = "thompson-a-any-b", Title = "a(a + b)*b", Difficulty = Difficulty.Advanced, Lesson = "L7", Statement = "Build an NFA for the regular expression a(a+b)*b.", Answer = AnswerKind.Nfa, Source = "Practice set", GivenRegex = "a(a+b)*b" },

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
        new() { Id = "prop-union-aa-bb", Title = "Union of contains aa and contains bb", Difficulty = Difficulty.Beginner, Lesson = "L8", Statement = "L₁ = { w | w contains aa }, L₂ = { w | w contains bb }. Build an NFA for L₁ + L₂ (union).", Answer = AnswerKind.Nfa, Source = "Practice set", Rule = Either(C(ConditionKind.Contains, "aa"), C(ConditionKind.Contains, "bb")) },
        new() { Id = "prop-intersection-odd", Title = "Intersection with odd length", Difficulty = Difficulty.Intermediate, Lesson = "L8", Statement = "L₁ = { w | w starts with a }, L₂ = { w | |w| is odd }. Build a DFA for L₁ ∩ L₂ with the product construction.", Answer = AnswerKind.Dfa, Source = "Practice set", Rule = Rule(C(ConditionKind.StartsWith, "a"), C(ConditionKind.LengthOdd)) },
        new() { Id = "prop-complement-ab", Title = "Complement of ends with ab", Difficulty = Difficulty.Beginner, Lesson = "L8", Statement = "Build a DFA for the complement of L = { w | w ends with ab }.", Answer = AnswerKind.Dfa, Source = "Practice set", Rule = Rule(C(ConditionKind.NotEndsWith, "ab")) },
        new() { Id = "prop-difference", Title = "Difference", Difficulty = Difficulty.Advanced, Lesson = "L8", Statement = "L₁ = { w | w starts with a }, L₂ = { w | w ends with a }. Build a DFA for the difference L₁ − L₂ = L₁ ∩ L₂′.", Answer = AnswerKind.Dfa, Source = "Practice set", Rule = Rule(C(ConditionKind.StartsWith, "a"), C(ConditionKind.NotEndsWith, "a")) },
        new() { Id = "prop-reversal", Title = "Reversal", Difficulty = Difficulty.Intermediate, Lesson = "L8", Statement = "L = { w | w starts with ab }. Build an NFA for the reversal Lᴿ = { wᴿ | w ∈ L }.", Answer = AnswerKind.Nfa, Source = "Practice set", Rule = Rule(C(ConditionKind.EndsWith, "ba")) },

        // L9: applications.
        new() { Id = "app-div-3", Title = "Binary numbers divisible by 3", Difficulty = Difficulty.Intermediate, Lesson = "L9", Statement = "A binary number w ∈ {0, 1}* is read from its most significant bit. Build a DFA that accepts the numbers divisible by 3 (take e as 0).", Answer = AnswerKind.Dfa, Alphabet = "01", Source = "Class example",
            Member = w => w.Aggregate(0, (r, c) => (r * 2 + (c - '0')) % 3) == 0 },
        new() { Id = "app-parity", Title = "Parity checker", Difficulty = Difficulty.Beginner, Lesson = "L9", Statement = "A parity checker reads a message w ∈ {0, 1}*. Build a DFA that accepts when w has an even number of 1s.", Answer = AnswerKind.Dfa, Alphabet = "01", Source = "Class example",
            Member = w => w.Count(c => c == '1') % 2 == 0 },
        new() { Id = "app-detector", Title = "Sequence detector for 101", Difficulty = Difficulty.Beginner, Lesson = "L9", Statement = "A sequence detector raises its output after the input ends in 101. Build a DFA over {0, 1} for the strings that end in 101.", Answer = AnswerKind.Dfa, Alphabet = "01", Source = "Class example",
            Member = w => w.EndsWith("101", StringComparison.Ordinal) },
        new() { Id = "app-even-binary", Title = "Even binary numbers", Difficulty = Difficulty.Beginner, Lesson = "L9", Statement = "A binary number w ∈ {0, 1}* is read from its most significant bit. Build a DFA that accepts the even numbers (take e as 0).", Answer = AnswerKind.Dfa, Alphabet = "01", Source = "Practice set",
            Member = w => w.Length == 0 || w[^1] == '0' },
        new() { Id = "app-div-4", Title = "Binary numbers divisible by 4", Difficulty = Difficulty.Intermediate, Lesson = "L9", Statement = "A binary number w ∈ {0, 1}* is read from its most significant bit. Build a DFA that accepts the numbers divisible by 4 (take e as 0).", Answer = AnswerKind.Dfa, Alphabet = "01", Source = "Practice set",
            Member = w => w.Aggregate(0, (r, c) => (r * 2 + (c - '0')) % 4) == 0 },
        new() { Id = "app-div-5", Title = "Binary numbers divisible by 5", Difficulty = Difficulty.Advanced, Lesson = "L9", Statement = "A binary number w ∈ {0, 1}* is read from its most significant bit. Build a DFA that accepts the numbers divisible by 5 (take e as 0).", Answer = AnswerKind.Dfa, Alphabet = "01", Source = "Practice set",
            Member = w => w.Aggregate(0, (r, c) => (r * 2 + (c - '0')) % 5) == 0 },
        new() { Id = "app-odd-parity", Title = "Odd parity checker", Difficulty = Difficulty.Beginner, Lesson = "L9", Statement = "An odd-parity checker reads a message w ∈ {0, 1}*. Build a DFA that accepts when w has an odd number of 1s.", Answer = AnswerKind.Dfa, Alphabet = "01", Source = "Practice set",
            Member = w => w.Count(c => c == '1') % 2 == 1 },
        new() { Id = "app-detector-110", Title = "Sequence detector for 110", Difficulty = Difficulty.Beginner, Lesson = "L9", Statement = "A sequence detector raises its output after the input ends in 110. Build a DFA over {0, 1} for the strings that end in 110.", Answer = AnswerKind.Dfa, Alphabet = "01", Source = "Practice set",
            Member = w => w.EndsWith("110", StringComparison.Ordinal) },
        new() { Id = "app-no-11", Title = "No two 1s in a row", Difficulty = Difficulty.Intermediate, Lesson = "L9", Statement = "A line code never sends two 1s in a row. Build a DFA over {0, 1} that accepts the valid messages, the ones without 11.", Answer = AnswerKind.Dfa, Alphabet = "01", Source = "Practice set",
            Member = w => !w.Contains("11", StringComparison.Ordinal) },
        new() { Id = "app-vending", Title = "Vending machine", Difficulty = Difficulty.Intermediate, Lesson = "L9", Statement = "A vending machine takes 5-peso coins (f) and 10-peso coins (t) and releases a drink when exactly 15 pesos are in. Build a DFA over {f, t} that accepts the coin sequences worth exactly 15 pesos.", Answer = AnswerKind.Dfa, Alphabet = "ft", Source = "Practice set",
            Member = w => w.Sum(c => c == 'f' ? 5 : 10) == 15 },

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
        new() { Id = "pump-anb2n", Title = "aⁿb²ⁿ is not regular", Difficulty = Difficulty.Intermediate, Lesson = "L10", Statement = "Use the pumping theorem to show that L = { aⁿb²ⁿ | n ≥ 0 } is not regular.", Answer = AnswerKind.Text, Source = "Practice set",
            Member = w => Blocks(w, 'a', 'b') is var (n, m) && n >= 0 && m == 2 * n,
            ModelAnswer = "Suppose L is regular with pumping length p. Take w = aᵖb²ᵖ ∈ L. Since |xy| ≤ p, y = aᵏ with k ≥ 1. Then xy²z = aᵖ⁺ᵏb²ᵖ, and 2(p + k) ≠ 2p, so xy²z ∉ L. This contradicts the theorem, so L is not regular." },
        new() { Id = "pump-n-less-m", Title = "aⁿbᵐ with n < m is not regular", Difficulty = Difficulty.Intermediate, Lesson = "L10", Statement = "Use the pumping theorem to show that L = { aⁿbᵐ | n < m } is not regular.", Answer = AnswerKind.Text, Source = "Practice set",
            Member = w => Blocks(w, 'a', 'b') is var (n, m) && n >= 0 && n < m,
            ModelAnswer = "Suppose L is regular with pumping length p. Take w = aᵖbᵖ⁺¹ ∈ L. Since |xy| ≤ p, y = aᵏ with k ≥ 1. Then xy²z = aᵖ⁺ᵏbᵖ⁺¹ has p + k ≥ p + 1 a's, at least as many as b's, so xy²z ∉ L. Contradiction, so L is not regular." },
        new() { Id = "pump-anban", Title = "aⁿbaⁿ is not regular", Difficulty = Difficulty.Beginner, Lesson = "L10", Statement = "Use the pumping theorem to show that L = { aⁿbaⁿ | n ≥ 0 } is not regular.", Answer = AnswerKind.Text, Source = "Practice set",
            Member = w => w.Count(c => c == 'b') == 1 && w.IndexOf('b') == w.Length - 1 - w.IndexOf('b'),
            ModelAnswer = "Suppose L is regular with pumping length p. Take w = aᵖbaᵖ ∈ L. Since |xy| ≤ p, y = aᵏ with k ≥ 1 lies before the b. Then xy²z = aᵖ⁺ᵏbaᵖ has more a's before the b than after it, so xy²z ∉ L. Contradiction." },
        new() { Id = "pump-ww", Title = "ww is not regular", Difficulty = Difficulty.Advanced, Lesson = "L10", Statement = "Use the pumping theorem to show that L = { ww | w ∈ {a, b}* } is not regular.", Answer = AnswerKind.Text, Source = "Practice set",
            Member = w => w.Length % 2 == 0 && w[..(w.Length / 2)] == w[(w.Length / 2)..],
            ModelAnswer = "Suppose L is regular with pumping length p. Take w = aᵖbaᵖb ∈ L. Since |xy| ≤ p, y = aᵏ with k ≥ 1 in the first block. Then xy²z = aᵖ⁺ᵏbaᵖb. If k is odd its length is odd; if k is even its first half is all a's while its second half contains both b's. Either way xy²z ∉ L. Contradiction." },
        new() { Id = "pump-anbncn", Title = "aⁿbⁿcⁿ is not regular", Difficulty = Difficulty.Beginner, Lesson = "L10", Statement = "Use the pumping theorem to show that L = { aⁿbⁿcⁿ | n ≥ 0 } over {a, b, c} is not regular.", Answer = AnswerKind.Text, Alphabet = "abc", Source = "Practice set",
            Member = w => w.Length % 3 == 0 && w == new string('a', w.Length / 3) + new string('b', w.Length / 3) + new string('c', w.Length / 3),
            ModelAnswer = "Suppose L is regular with pumping length p. Take w = aᵖbᵖcᵖ ∈ L. Since |xy| ≤ p, y = aᵏ with k ≥ 1. Then xy²z = aᵖ⁺ᵏbᵖcᵖ has more a's than b's, so xy²z ∉ L. Contradiction." },
        new() { Id = "pump-square", Title = "aⁿ with n a perfect square is not regular", Difficulty = Difficulty.Advanced, Lesson = "L10", Statement = "Use the pumping theorem to show that L = { aⁿ | n is a perfect square } over {a} is not regular.", Answer = AnswerKind.Text, Alphabet = "a", Source = "Practice set",
            Member = w => w.All(c => c == 'a') && (int)Math.Round(Math.Sqrt(w.Length)) is var r && r * r == w.Length,
            ModelAnswer = "Suppose L is regular with pumping length p. Take w = a^(p²) ∈ L and let |y| = k with 1 ≤ k ≤ p. Then |xy²z| = p² + k, and p² < p² + k ≤ p² + p < (p + 1)², so p² + k is not a perfect square and xy²z ∉ L. Contradiction." },
        new() { Id = "pump-prime", Title = "aⁿ with n prime is not regular", Difficulty = Difficulty.Advanced, Lesson = "L10", Statement = "Use the pumping theorem to show that L = { aⁿ | n is prime } over {a} is not regular.", Answer = AnswerKind.Text, Alphabet = "a", Source = "Practice set",
            Member = w => w.All(c => c == 'a') && w.Length >= 2 && Enumerable.Range(2, Math.Max(0, (int)Math.Sqrt(w.Length) - 1)).All(d => w.Length % d != 0),
            ModelAnswer = "Suppose L is regular with pumping length p. Take a prime q ≥ p + 2 and w = a^q ∈ L, with |y| = k, 1 ≤ k ≤ p. Pump i = q − k times: |xyⁱz| = (q − k) + (q − k)k = (q − k)(1 + k). Both factors are greater than 1, since q − k ≥ 2 and k ≥ 1, so the length is not prime and xyⁱz ∉ L. Contradiction." },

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
        new() { Id = "cfg-anb2n", Title = "aⁿb²ⁿ", Difficulty = Difficulty.Beginner, Lesson = "L11", Statement = "L = { aⁿb²ⁿ | n ≥ 0 }. Give a context-free grammar for L.", Answer = AnswerKind.Grammar, Source = "Practice set",
            Member = w => Blocks(w, 'a', 'b') is var (n, m) && n >= 0 && m == 2 * n, ModelAnswer = "S → aSbb | e" },
        new() { Id = "cfg-n-le-m", Title = "aⁿbᵐ with n ≤ m", Difficulty = Difficulty.Intermediate, Lesson = "L11", Statement = "L = { aⁿbᵐ | n ≤ m }. Give a context-free grammar for L.", Answer = AnswerKind.Grammar, Source = "Practice set",
            Member = w => Blocks(w, 'a', 'b') is var (n, m) && n >= 0 && n <= m, ModelAnswer = "S → aSb | B\nB → bB | e" },
        new() { Id = "cfg-anbmcn", Title = "aⁿbᵐcⁿ", Difficulty = Difficulty.Intermediate, Lesson = "L11", Statement = "L = { aⁿbᵐcⁿ | n, m ≥ 0 } over {a, b, c}. Give a context-free grammar for L.", Answer = AnswerKind.Grammar, Alphabet = "abc", Source = "Practice set",
            Member = w => Blocks(w, 'a', 'b', 'c') is var (n, _, k) && n >= 0 && n == k, ModelAnswer = "S → aSc | B\nB → bB | e" },
        new() { Id = "cfg-equal", Title = "Equal a's and b's", Difficulty = Difficulty.Advanced, Lesson = "L11", Statement = "L = { w ∈ {a, b}* | w has as many a's as b's }. Give a context-free grammar for L.", Answer = AnswerKind.Grammar, Source = "Practice set",
            Member = w => Count(w, 'a') == Count(w, 'b'), ModelAnswer = "S → aSbS | bSaS | e" },

        // L12: regular grammars.
        new() { Id = "rg-aaa-bbb", Title = "Starts and ends with aaa, contains bbb", Difficulty = Difficulty.Intermediate, Lesson = "L12", Statement = Set("w starts and ends with aaa and contains bbb") + ". Give a regular grammar for L.", Answer = AnswerKind.RegularGrammar, Source = "Prefinal review",
            Rule = Rule(C(ConditionKind.StartsWith, "aaa"), C(ConditionKind.EndsWith, "aaa"), C(ConditionKind.Contains, "bbb")) },
        new() { Id = "rg-not-baba", Title = "Does not end with baba", Difficulty = Difficulty.Intermediate, Lesson = "L12", Statement = Set("w does not end with baba") + ". Give a regular grammar for L.", Answer = AnswerKind.RegularGrammar, Source = "Prefinal review",
            Rule = Rule(C(ConditionKind.NotEndsWith, "baba")) },
        new() { Id = "rg-not-bbaa", Title = "Does not contain bbaa", Difficulty = Difficulty.Intermediate, Lesson = "L12", Statement = Set("w does not contain bbaa") + ". Give a regular grammar for L.", Answer = AnswerKind.RegularGrammar, Source = "Prefinal review",
            Rule = Rule(C(ConditionKind.NotContains, "bbaa")) },
        new() { Id = "rg-bb-aaa", Title = "Starts and ends with bb, contains aaa", Difficulty = Difficulty.Intermediate, Lesson = "L12", Statement = Set("w starts and ends with bb and contains aaa") + ". Give a regular grammar for L.", Answer = AnswerKind.RegularGrammar, Source = "Prefinal review",
            Rule = Rule(C(ConditionKind.StartsWith, "bb"), C(ConditionKind.EndsWith, "bb"), C(ConditionKind.Contains, "aaa")) },
        new() { Id = "rg-start-ab", Title = "Starts with ab", Difficulty = Difficulty.Beginner, Lesson = "L12", Statement = Set("w starts with ab") + ". Give a regular grammar for L.", Answer = AnswerKind.RegularGrammar, Source = "Practice set",
            Rule = Rule(C(ConditionKind.StartsWith, "ab")) },
        new() { Id = "rg-end-bb", Title = "Ends with bb", Difficulty = Difficulty.Beginner, Lesson = "L12", Statement = Set("w ends with bb") + ". Give a regular grammar for L.", Answer = AnswerKind.RegularGrammar, Source = "Practice set",
            Rule = Rule(C(ConditionKind.EndsWith, "bb")) },
        new() { Id = "rg-contains-aba", Title = "Contains aba", Difficulty = Difficulty.Beginner, Lesson = "L12", Statement = Set("w contains aba") + ". Give a regular grammar for L.", Answer = AnswerKind.RegularGrammar, Source = "Practice set",
            Rule = Rule(C(ConditionKind.Contains, "aba")) },
        new() { Id = "rg-even-b", Title = "Even number of b's", Difficulty = Difficulty.Beginner, Lesson = "L12", Statement = Set("w has an even number of b's") + ". Give a regular grammar for L.", Answer = AnswerKind.RegularGrammar, Source = "Practice set",
            Rule = Rule(C(ConditionKind.EvenCount, "b")) },
        new() { Id = "rg-len-odd", Title = "Odd length", Difficulty = Difficulty.Beginner, Lesson = "L12", Statement = Set("|w| is odd") + ". Give a regular grammar for L.", Answer = AnswerKind.RegularGrammar, Source = "Practice set",
            Rule = Rule(C(ConditionKind.LengthOdd)) },
        new() { Id = "rg-no-aa", Title = "Does not contain aa", Difficulty = Difficulty.Intermediate, Lesson = "L12", Statement = Set("w does not contain aa") + ". Give a regular grammar for L.", Answer = AnswerKind.RegularGrammar, Source = "Practice set",
            Rule = Rule(C(ConditionKind.NotContains, "aa")) },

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
        new() { Id = "pda-anb2n", Title = "aⁿb²ⁿ", Difficulty = Difficulty.Beginner, Lesson = "L13", Statement = "L = { aⁿb²ⁿ | n ≥ 0 }. Build a PDA for L.", Answer = AnswerKind.Pda, Source = "Practice set",
            Member = w => Blocks(w, 'a', 'b') is var (n, m) && n >= 0 && m == 2 * n, ModelAnswer = "S → aSbb | e" },
        new() { Id = "pda-anbn1", Title = "aⁿbⁿ⁺¹", Difficulty = Difficulty.Beginner, Lesson = "L13", Statement = "L = { aⁿbⁿ⁺¹ | n ≥ 0 }. Build a PDA for L.", Answer = AnswerKind.Pda, Source = "Practice set",
            Member = w => Blocks(w, 'a', 'b') is var (n, m) && n >= 0 && m == n + 1, ModelAnswer = "S → aSb | b" },
        new() { Id = "pda-n-le-m", Title = "aⁿbᵐ with n ≤ m", Difficulty = Difficulty.Intermediate, Lesson = "L13", Statement = "L = { aⁿbᵐ | n ≤ m }. Build a PDA for L.", Answer = AnswerKind.Pda, Source = "Practice set",
            Member = w => Blocks(w, 'a', 'b') is var (n, m) && n >= 0 && n <= m, ModelAnswer = "S → aSb | B\nB → bB | e" },
        new() { Id = "pda-anbmcn", Title = "aⁿbᵐcⁿ", Difficulty = Difficulty.Intermediate, Lesson = "L13", Statement = "L = { aⁿbᵐcⁿ | n, m ≥ 0 } over {a, b, c}. Build a PDA for L.", Answer = AnswerKind.Pda, Alphabet = "abc", Source = "Practice set",
            Member = w => Blocks(w, 'a', 'b', 'c') is var (n, _, k) && n >= 0 && n == k, ModelAnswer = "S → aSc | B\nB → bB | e" },
        new() { Id = "pda-palindrome", Title = "Palindromes", Difficulty = Difficulty.Advanced, Lesson = "L13", Statement = "L = { w ∈ {a, b}* | w = wᴿ } (palindromes). Build a PDA for L.", Answer = AnswerKind.Pda, Source = "Practice set",
            Member = w => w.SequenceEqual(w.Reverse()), ModelAnswer = "S → aSa | bSb | a | b | e" },

        // L14: Turing machines in the class notation.
        new() { Id = "tm-starts-aaa", Title = "Starts with aaa", Difficulty = Difficulty.Beginner, Lesson = "L14", Statement = Set("w starts with aaa") + ". Build a Turing machine that leaves Y or N.", Answer = AnswerKind.Turing, Source = "Turing machine notes",
            Rule = Rule(C(ConditionKind.StartsWith, "aaa")) },
        new() { Id = "tm-contains-aaa", Title = "Contains aaa", Difficulty = Difficulty.Intermediate, Lesson = "L14", Statement = Set("w contains aaa") + ". Build a Turing machine that leaves Y or N.", Answer = AnswerKind.Turing, Source = "Turing machine notes",
            Rule = Rule(C(ConditionKind.Contains, "aaa")) },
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

    private static Func<Automaton> Thompson(string regex) => () => EpsilonNfa.FromRegex(RegexParser.Parse(regex)).ToAutomaton("ab");

    /// <summary>A hand-drawn NFA over {a, b}; an empty label is an e-move and a longer one reads that string.</summary>
    private static Automaton Nfa(string name, string start, string[] finals, params (string From, string Read, string To)[] arrows)
    {
        var m = new Automaton { Kind = MachineKind.Nfa, Name = name, Alphabet = ['a', 'b'] };
        foreach (var state in arrows.SelectMany(a => new[] { a.From, a.To }).Prepend(start).Distinct())
        {
            m.States.Add(new StateNode { Name = state, IsInitial = state == start, IsFinal = finals.Contains(state) });
        }
        foreach (var (from, read, to) in arrows) m.Transitions.Add(new TransitionRule { From = from, To = to, Read = read });
        m.ArrangeLeftToRight();
        return m;
    }

    /// <summary>The run lengths of w = x₁ⁱ x₂ʲ, or (-1, -1) when w is not of that form.</summary>
    private static (int, int) Blocks(string w, char first, char second)
    {
        var i = 0;
        while (i < w.Length && w[i] == first) i++;
        var j = i;
        while (j < w.Length && w[j] == second) j++;
        return j == w.Length ? (i, j - i) : (-1, -1);
    }

    /// <summary>The run lengths of w = x₁ⁱ x₂ʲ x₃ᵏ, or (-1, -1, -1) when w is not of that form.</summary>
    private static (int, int, int) Blocks(string w, char first, char second, char third)
    {
        var i = 0;
        while (i < w.Length && w[i] == first) i++;
        var j = i;
        while (j < w.Length && w[j] == second) j++;
        var k = j;
        while (k < w.Length && w[k] == third) k++;
        return k == w.Length ? (i, j - i, k - j) : (-1, -1, -1);
    }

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
