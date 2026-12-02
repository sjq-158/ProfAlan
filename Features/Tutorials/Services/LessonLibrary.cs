using ProfAlan.Features.Tutorials.Models;

namespace ProfAlan.Features.Tutorials.Services;

/// <summary>
/// The fourteen lessons of the course, L1 to L14, each placed inside the topic it belongs to and
/// paired with an interactive demo. Written against Lewis &amp; Papadimitriou, 2nd edition.
/// </summary>
public static class LessonLibrary
{
    public static IReadOnlyList<Subtopic> For(string slug) => All.Where(s => s.TopicSlug == slug).ToList();

    public static readonly IReadOnlyList<Subtopic> All =
    [
        new("languages", "", "Defining languages with + and concatenation",
        [
            "A language is often described by a property of its strings, such as \"w starts with aa\". Properties can be combined: inside a group every condition must hold (and), and a condition may allow several strings (starts with aa or bb).",
            "Whole languages combine too. The union L₁ + L₂ holds the strings of either language. The concatenation L₁L₂ holds every string xy with x ∈ L₁ and y ∈ L₂. Concatenation binds tighter than union, exactly as in regular expressions."
        ], new("Union and concatenation", ["L₁ = { w | w starts with a }", "L₂ = { w | |w| is even }", "L₁ + L₂ ∋ a, aa, bb, ab, …", "L₁L₂ ∋ a, aab, abb, aaa…"]), "language-ops",
        [new("x ∈ L₁ and y ∈ L₂. Which string is always in L₁L₂?", ["yx", "xy", "x + y"], 1, "Concatenation puts a string of L₁ first, then a string of L₂.")]),

        new("regex", "L1", "Language to regular expression",
        [
            "Turn each property into a piece of the expression. Anything is (a + b)*, a fixed prefix comes first, a fixed suffix comes last, and a required substring sits between two (a + b)*.",
            "\"And\" is the hard part: contains aa and bb needs both orders, (a+b)*aa(a+b)*bb(a+b)* + (a+b)*bb(a+b)*aa(a+b)*. Counting properties use a starred block, as in a*(ba*ba*ba*)* for a number of b's divisible by 3."
        ], new("From the quiz", ["starts with aa, ends with bb   aa(a + b)*bb", "contains aa or bb             (a + b)*(aa + bb)(a + b)*", "|w| ≤ 3                        (e + a + b)(e + a + b)(e + a + b)", "|w| > 3                        (a + b)(a + b)(a + b)(a + b)(a + b)*"]), "L1",
        [new("Which expression describes |w| > 3 over {a, b}?", ["(a + b)(a + b)(a + b)(a + b)*", "(a + b)(a + b)(a + b)(a + b)(a + b)*", "(a + b)*(a + b)(a + b)(a + b)"], 1, "Four symbols are required, then any number more.")]),

        new("regex", "L6", "DFA to regular expression",
        [
            "State elimination turns a finite automaton into an expression. Add a new start s with an e-arrow into the old start and a new final f with e-arrows from every final state, then remove the other states one by one.",
            "Removing q replaces each path p → q → r by one arrow p → r labelled R₁R₂*R₃, where R₂ is q's self-loop. Parallel arrows are joined with +. When only s and f remain, the label from s to f is the expression."
        ], new("Removing one state", ["p --a--> q, q --b--> q, q --a--> r", "remove q:  p --ab*a--> r"]), "L6",
        [new("When you eliminate q, what does its self-loop labelled R become on the new arrows?", ["R", "R*", "nothing"], 1, "A path may go around the loop any number of times, so the new label includes R*.")]),

        new("regex", "L7", "Regular expression to NFA",
        [
            "Thompson's construction builds an NFA piece by piece. A symbol a is a start and a final state joined by an arrow a. For R₁ + R₂, a new start has e-arrows into both machines; for R₁R₂, the end of the first machine has an e-arrow into the second; for R*, e-arrows allow skipping the machine or repeating it.",
            "The result has e-moves and is easy to build mechanically. It can then be converted to a DFA with the subset construction (L4 and L5)."
        ], new("Pieces of the construction", ["a        s --a--> f", "R₁ + R₂  s --e--> R₁, s --e--> R₂", "R₁R₂     end of R₁ --e--> start of R₂", "R*       s --e--> R, R --e--> R again, s --e--> f"]), "L7",
        [new("In Thompson's construction, how is R₁ + R₂ built?", ["A new start with e-arrows into both machines", "The two machines in a row", "A self-loop on R₁"], 0, "Union lets the machine choose either branch, which is what the two e-arrows do.")]),

        new("dfa", "L2", "Language to DFA",
        [
            "Give each state a job: what it remembers about the input so far. For starts with aab, states count how much of aab has been read, and a mismatch goes to a dead state d that loops on every symbol and is not final.",
            "For contains or ends with, a mismatch does not restart from nothing: it falls back to the longest part of the pattern that is still matched. Combine properties with the product construction, which runs two DFAs side by side."
        ], new("starts with aab", ["q0 --a--> q1 --a--> q2 --b--> q3 (final), q3 loops on a, b", "every other symbol goes to the dead state d"]), "L2",
        [new("What is a dead state?", ["A final state with no arrows", "A non-final state that loops on every symbol", "The start state of an empty DFA"], 1, "Once a string reaches it, no ending can make the string accepted.")]),

        new("dfa", "L8", "Properties of finite automata",
        [
            "Regular languages are closed under union, concatenation, Kleene star, complement and intersection. Union, concatenation and star are built with e-arrows between NFAs, as in Thompson's construction.",
            "Complement needs a DFA with δ total: swap final and non-final states. Intersection runs both DFAs at once on pairs of states (the product construction) and accepts when both do. By De Morgan, L₁ ∩ L₂ is also the complement of the union of the complements."
        ], new("Product construction", ["state (p, q): M₁ is in p, M₂ is in q", "δ((p, q), a) = (δ₁(p, a), δ₂(q, a))", "∩: final when p ∈ F₁ and q ∈ F₂   +: when either is final"]), "L8",
        [new("How do you build a DFA for the complement of L(M)?", ["Reverse every arrow", "Swap final and non-final states of a complete DFA", "Add e-arrows to the start"], 1, "A complete DFA ends in exactly one state on each string, so swapping F accepts exactly the other strings.")]),

        new("dfa", "L9", "Applications of finite automata",
        [
            "Many everyday programs are finite-state machines: a lexer recognising identifiers and numbers, a vending machine counting coins, a parity checker on a serial line, or a circuit that detects a bit pattern.",
            "Coding one is direct: keep the current state in a variable, and for each input symbol look up the next state in δ. The program accepts when the final state is in F. The demo writes this code for you from any DFA."
        ], new("A DFA as code", ["state = s", "for each symbol c in w: state = δ(state, c)", "accept if state ∈ F"]), "L9",
        [new("Reading a binary number from its first bit, which value does a divisible-by-3 DFA remember?", ["The last bit", "The number mod 3", "The number of 1s"], 1, "Appending a bit b turns value v into 2v + b, so v mod 3 is all that matters.")]),

        new("dfa", "L10", "Pumping theorem",
        [
            "If L is regular, there is a number p such that every w ∈ L with |w| ≥ p can be written w = xyz with |xy| ≤ p and |y| ≥ 1, and xyⁱz ∈ L for every i ≥ 0. The reason: a DFA with p states must repeat a state while reading the first p symbols, and the loop between the repeats can be taken any number of times.",
            "To show a language is not regular, play against the theorem: for any p, pick a string in L of length at least p, and show that every allowed split has some i with xyⁱz ∉ L."
        ], new("aⁿbⁿ is not regular", ["w = aᵖbᵖ", "|xy| ≤ p, so y = aᵏ with k ≥ 1", "xy²z = aᵖ⁺ᵏbᵖ ∉ L"]), "L10",
        [new("In the pumping theorem, which condition does the split w = xyz satisfy?", ["|y| = 0", "|xy| ≤ p and |y| ≥ 1", "|z| ≤ p"], 1, "y is the non-empty loop found within the first p symbols.")]),

        new("nfa", "L3", "Language to NFA",
        [
            "An NFA may guess. For contains bbaa, stay in q0 on any symbol, then guess where bbaa starts: one arrow labelled bbaa reaches the final state, which loops on a and b. In the class notation an NFA arrow may read a whole string.",
            "Union is easiest with e-arrows: for starts with bab or ends with aba, the start has an e-arrow into a machine for each part."
        ], new("starts with bab or ends with aba", ["q0 --e--> q1 --bab--> q2 (final), q2 loops on a, b", "q0 --e--> q3, q3 loops on a, b, q3 --aba--> q4 (final)"]), "L3",
        [new("When does an NFA accept w?", ["When every run ends in a final state", "When some run reads all of w and ends in a final state", "When it never gets stuck"], 1, "One successful computation is enough.")]),

        new("nfa", "L4", "NFA to DFA",
        [
            "The subset construction simulates every run at once. Each DFA state is a set of NFA states; the start is {s}, and δ'(Q, a) is the set of states reachable from any state in Q by reading a.",
            "A DFA state is final when its set contains an NFA final state. The empty set ∅ is the dead state. Only sets that can actually be reached are drawn."
        ], new("Ends with ab", ["{q0} --a--> {q0, q1} --b--> {q0, q2} (final)", "{q0} --b--> {q0}"]), "L4",
        [new("In the subset construction, when is a DFA state final?", ["When all its NFA states are final", "When it contains some NFA final state", "When it is the full set K"], 1, "Some run of the NFA is in a final state.")]),

        new("nfa", "L5", "NFA with e-moves to DFA",
        [
            "With e-moves, first find E(q), the e-closure: every state reachable from q using only e-arrows, including q itself. The DFA starts in E(s).",
            "On symbol a, take every a-arrow from the current set, then close the result under e-arrows. This is the construction Lewis and Papadimitriou use to prove that NFAs and DFAs accept the same languages."
        ], new("e-closure", ["E(q) = { p | q ⊢* p using e-arrows only }", "δ'(Q, a) = ⋃ E(p) over every a-arrow q → p with q ∈ Q"]), "L5",
        [new("What is E(q)?", ["The states reachable from q by e-arrows, including q", "The final states of the NFA", "The states that have an e-arrow into q"], 0, "The closure follows e-arrows forward from q.")]),

        new("cfg", "L11", "From a language to a context-free grammar",
        [
            "Look for matching parts. aⁿbⁿ wraps a's around b's: S → aSb | e. For aⁿbᵐcᵐdⁿ, the outer pair a…d wraps an inner pair b…c: S → aSd | A, A → bAc | e.",
            "Counting properties such as \"twice as many a's as b's\" need rules that add the symbols together, in every order: S → SS | aSaSbS | aSbSaS | bSaSaS | e."
        ], new("Nested pairs", ["L = { aⁿbᵐcᵐdⁿ | n, m ≥ 0 }", "S → aSd | A", "A → bAc | e"]), "L11",
        [new("Which grammar generates { aⁿbⁿ | n ≥ 0 }?", ["S → aS | bS | e", "S → aSb | e", "S → ab | e"], 1, "Each step adds one a and one b around the middle.")]),

        new("cfg", "L12", "Regular grammars",
        [
            "A regular (right-linear) grammar has only rules A → wB and A → w, with w a string of terminals. These grammars generate exactly the regular languages.",
            "From a DFA, take one variable per state: A → aB for each arrow A --a--> B, and A → e for each final state. The dead state is left out because it derives nothing."
        ], new("From a DFA", ["δ(S, a) = A   gives  S → aA", "A is final     gives  A → e"]), "L12",
        [new("Which rule is not allowed in a regular grammar?", ["A → aB", "A → e", "A → BC"], 2, "A right-linear rule has at most one variable, at the very end.")]),

        new("pda", "L13", "From a language to a PDA",
        [
            "Use the stack to remember what must still match. For aⁿbⁿ: push a for each a, pop an a for each b, and accept with an empty stack in a final state.",
            "Any context-free grammar converts to a PDA with one looping state that keeps the leftmost derivation on its stack (Lemma 3.4.1): replace a variable on top by a rule body, and pop a terminal when it matches the input. Every regular language is context-free too: a DFA is a PDA that never uses its stack."
        ], new("aⁿbⁿ", ["((s, a, e), (s, a))   push", "((s, b, a), (f, e))   start popping", "((f, b, a), (f, e))   keep popping"]), "L13",
        [new("A PDA for aⁿbⁿ reads b. What should it do?", ["Push b", "Pop an a", "Ignore the stack"], 1, "Each b cancels one a that was pushed earlier.")]),

        new("tm", "L14", "Turing machines in the class notation",
        [
            "Any language with a DFA has a decider drawn with basic machines: > L# moves to the start of #w#, then one R per DFA state reads the next symbol, and on # the machine erases the tape and writes Y (accept) or N (reject).",
            "The same plan reads ends with right to left with L, and uses powers such as R²# when a machine moves past two blanks, as in Copy."
        ], new("Any DFA as a decider", ["> L# --> R (state q0)", "R --a--> R for δ(q, a), on every symbol", "R --#--> R# E Y R if q ∈ F, else E N R"]), "L14",
        [new("In the class notation, what does R²# mean?", ["Move right twice", "Run R# twice", "Write # twice"], 1, "The power repeats the machine R#.")])
    ];
}
