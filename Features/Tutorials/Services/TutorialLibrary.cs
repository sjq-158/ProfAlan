using ProfAlan.Features.Tutorials.Models;

namespace ProfAlan.Features.Tutorials.Services;

/// <summary>Short tutorials written against Lewis &amp; Papadimitriou, 2nd edition, in the book's notation.</summary>
public static class TutorialLibrary
{
    public static readonly IReadOnlyList<Tutorial> All =
    [
        new("languages", 1, "Strings and Languages", "alphabet",
            "The vocabulary every other topic is built on.",
            "Everything in automata theory is a set of strings. An alphabet gives the symbols, strings are finite sequences of them, and a language is just a chosen set of strings. Once this vocabulary is clear, every machine in the course is simply a way of deciding which strings belong to a language.",
            [
                new("Alphabets and strings",
                [
                    "An alphabet Σ is a finite set of symbols, such as Σ = {a, b}. A string over Σ is a finite sequence of those symbols, like abba.",
                    "The empty string has no symbols at all. The textbook writes it as e, and its length |e| is 0."
                ], new("Strings over {a, b}", ["Σ = {a, b}", "|abba| = 4", "|e| = 0"])),
                new("Σ* and languages",
                [
                    "Σ* is the set of every string over Σ, listed shortest first. A language is any subset of Σ*.",
                    "Languages are usually given in set-builder notation, which states the property a string must have."
                ], new("A language and its first members", ["Σ* = {e, a, b, aa, ab, ba, bb, aaa, ...}", "L = { w ∈ {a,b}* | w ends in bb }", "L = {bb, abb, bbb, aabb, ...}"])),
                new("Building new languages",
                [
                    "Concatenation glues strings: x = ab and y = ba give xy = abba. For languages, L₁L₂ is every way of writing a string of L₁ followed by a string of L₂.",
                    "The Kleene star L* joins zero or more strings from L, so e ∈ L* always."
                ], new("Star of a language", ["L = {ab}", "L* = {e, ab, abab, ababab, ...}"]))
            ],
            [
                new("What is |e|, the length of the empty string?", ["1", "0", "Undefined"], 1, "e has no symbols, so its length is 0."),
                new("Which string is in L = { w ∈ {a,b}* | w ends in bb }?", ["bba", "abb", "ab"], 1, "Only abb has bb as its last two symbols."),
                new("Is e always in L*?", ["Yes", "Only if e ∈ L", "No"], 0, "L* joins zero or more strings from L, and joining zero strings gives e.")
            ],
            "regex"),

        new("regex", 2, "Regular Expressions", "regex",
            "A compact algebra for describing regular languages.",
            "A regular expression describes a language with three operations: union, concatenation and star. They describe exactly the languages that finite automata accept, so they are often the fastest way to write a language down before building a machine for it.",
            [
                new("The three operations",
                [
                    "α ∪ β matches anything either side matches. αβ matches a string of α followed by a string of β. α* matches zero or more strings of α joined together.",
                    "Star binds tightest, then concatenation, then union, so ab* means a(b*), not (ab)*."
                ], new("Reading an expression", ["a ∪ b      one a or one b", "ab*        a, then any number of b's", "(ab)*      any number of ab blocks"])),
                new("Writing an expression from a description",
                [
                    "Split the description into parts that must come in order, then fill each part with what may appear there.",
                    "For \"starts with a and ends with bb\", the string is an a, then anything, then bb."
                ], new("Starts with a, ends with bb", ["a           the first symbol", "(a ∪ b)*    anything in the middle", "bb          the last two symbols", "a(a ∪ b)*bb"])),
                new("Kleene's theorem",
                [
                    "A language is regular exactly when some regular expression describes it, and exactly when some finite automaton accepts it.",
                    "ProfAlan writes union as ∪ but also accepts + and |, and e for the empty string."
                ])
            ],
            [
                new("Which string does a(a ∪ b)*bb accept?", ["abb", "bbb", "ab"], 0, "abb starts with a and ends with bb; the middle part matches e."),
                new("What does ab* match?", ["Any number of ab blocks", "a followed by any number of b's", "Only ab"], 1, "Star binds tighter than concatenation, so ab* is a(b*)."),
                new("Does (a ∪ b)* match the empty string?", ["Yes", "No"], 0, "Star allows zero repetitions, which gives e.")
            ],
            "regex"),

        new("dfa", 3, "Deterministic Finite Automata", "graph",
            "A machine that reads once, left to right, and is always in exactly one state.",
            "A deterministic finite automaton reads its input one symbol at a time and keeps only its current state in memory. Each state has exactly one arrow for every symbol, so the next move is never a choice. If the machine ends in a final state when the input runs out, the string is accepted.",
            [
                new("The quintuple",
                [
                    "A DFA is M = (K, Σ, δ, s, F): a finite set of states K, an alphabet Σ, a transition function δ : K × Σ → K, an initial state s and final states F ⊆ K.",
                    "In diagrams, states are dots, the start state has an arrow coming in, and final states have a ring."
                ], new("Ends in bb", ["K = {q0, q1, q2}    s = q0    F = {q2}", "δ(q0, a) = q0    δ(q0, b) = q1", "δ(q1, a) = q0    δ(q1, b) = q2", "δ(q2, a) = q0    δ(q2, b) = q2"])),
                new("Configurations and acceptance",
                [
                    "A configuration (q, w) is the current state and the unread input. One step reads a symbol: (q, aw) ⊢ (p, w) when δ(q, a) = p.",
                    "M accepts w iff (s, w) ⊢* (q, e) for some final state q."
                ], new("Running abb", ["(q0, abb) ⊢ (q0, bb)", "         ⊢ (q1, b)", "         ⊢ (q2, e)    q2 ∈ F, accepted"])),
                new("Trap states",
                [
                    "δ must be defined for every state and symbol. When a string can never be accepted once a symbol is read, send that arrow to a trap state that loops on every symbol and is not final."
                ])
            ],
            [
                new("How many arrows must leave each DFA state when Σ = {a, b}?", ["At least one", "Exactly two, one per symbol", "Any number"], 1, "δ is a function on K × Σ, so each state has exactly one arrow per symbol."),
                new("When does a DFA accept w?", ["When it reads an a", "When it ends in a final state after reading all of w", "When it visits a final state at any time"], 1, "Acceptance is (s, w) ⊢* (q, e) with q ∈ F: the input must be used up."),
                new("In the \"ends in bb\" DFA, where does abba end?", ["q2", "q0", "q1"], 1, "After abb the machine is in q2, and the final a sends it back to q0.")
            ],
            "dfa"),

        new("nfa", 4, "Nondeterministic Automata", "split",
            "Machines that may guess; one good guess is enough to accept.",
            "A nondeterministic finite automaton may have several arrows for the same symbol, arrows that read nothing, or none at all. It accepts if any of its possible computations ends in a final state. NFAs are often much smaller to draw, yet they accept exactly the same languages as DFAs.",
            [
                new("The transition relation",
                [
                    "An NFA is M = (K, Σ, Δ, s, F) where Δ ⊆ K × Σ* × K is a relation, not a function. An arrow may read one symbol, a whole string, or e.",
                    "(q, uw) ⊢ (p, w) whenever (q, u, p) ∈ Δ."
                ], new("Contains bba", ["(q0, a, q0)    (q0, b, q0)", "(q0, bba, q1)", "(q1, a, q1)    (q1, b, q1)"])),
                new("Accepting by a good guess",
                [
                    "Some computations may get stuck or end in non-final states. That does not matter: w is accepted if at least one computation reaches a final state with all input read."
                ], new("One accepting computation of abbab", ["(q0, abbab) ⊢ (q0, bbab)", "           ⊢ (q1, b)", "           ⊢ (q1, e)    accepted"])),
                new("NFAs and DFAs are equally powerful",
                [
                    "The subset construction turns any NFA into a DFA whose states are sets of NFA states. The DFA may be larger, but it accepts the same language."
                ])
            ],
            [
                new("An NFA accepts w when...", ["every computation ends in a final state", "at least one computation ends in a final state with all input read", "it never gets stuck"], 1, "One successful computation is enough."),
                new("Can an NFA arrow read the empty string e?", ["Yes", "No"], 0, "Δ ⊆ K × Σ* × K, and e ∈ Σ*."),
                new("Is every NFA language also accepted by some DFA?", ["Yes, by the subset construction", "No, NFAs are more powerful"], 0, "Theorem 2.2.1 builds an equivalent DFA from any NFA.")
            ],
            "nfa"),

        new("cfg", 5, "Context-Free Grammars", "grammar",
            "Rules that generate a language by rewriting variables.",
            "A context-free grammar starts from a start symbol and repeatedly replaces a variable using one of its rules. When only terminals are left, the result is a string of the language. Grammars can describe nested structure, such as matching brackets, that finite automata cannot.",
            [
                new("The grammar G = (V, Σ, R, S)",
                [
                    "V is the alphabet of variables and terminals, Σ ⊆ V the terminals, S the start variable, and R a finite set of rules A → u.",
                    "Alternatives for the same variable are written with |, and e stands for the empty string."
                ], new("Equal a's then b's", ["S → aSb | e"])),
                new("Derivations",
                [
                    "One step replaces a variable by the right side of one of its rules. A leftmost derivation always rewrites the leftmost variable.",
                    "L(G) is every terminal string that S derives."
                ], new("Deriving aabb", ["S ⇒ aSb", "  ⇒ aaSbb", "  ⇒ aabb"])),
                new("Parse trees",
                [
                    "Every derivation draws a parse tree: the root is S, each rule use adds children, and the leaves read left to right spell the string."
                ])
            ],
            [
                new("Which string does S → aSb | e generate?", ["aab", "aabb", "abab"], 1, "Each rule use adds one a on the left and one b on the right."),
                new("What does a leftmost derivation rewrite at each step?", ["The longest variable", "The leftmost variable", "Any variable"], 1, "That is the definition of a leftmost derivation."),
                new("Is e in the language of S → aSb | e?", ["Yes", "No"], 0, "S ⇒ e in one step.")
            ],
            "cfg"),

        new("pda", 6, "Pushdown Automata", "stack",
            "A finite automaton with a stack, matched to context-free languages.",
            "A pushdown automaton is a finite automaton that can also push and pop symbols on a stack. The stack lets it count and match, for example one b for every a. PDAs accept exactly the context-free languages.",
            [
                new("The sextuple",
                [
                    "A PDA is M = (K, Σ, Γ, Δ, s, F), where Γ is the stack alphabet.",
                    "A transition ((p, a, β), (q, γ)) means: in state p, reading a, with β on top of the stack, go to q and replace β by γ. Either a, β or γ may be e."
                ], new("aⁿbⁿ", ["((s, a, e), (s, a))     push an a for each a", "((s, b, a), (f, e))     first b pops an a", "((f, b, a), (f, e))     each later b pops an a"])),
                new("Acceptance needs an empty stack",
                [
                    "A configuration is (q, w, α): state, unread input, and stack with its top written first.",
                    "M accepts w iff (s, w, e) ⊢* (p, e, e) with p ∈ F: the input is used up, the stack is empty and the state is final."
                ], new("Running aabb", ["(s, aabb, e) ⊢ (s, abb, a)", "             ⊢ (s, bb, aa)", "             ⊢ (f, b, a)", "             ⊢ (f, e, e)    accepted"]))
            ],
            [
                new("What must be true for a PDA to accept?", ["The state is final", "The state is final, the input is read and the stack is empty", "The stack is empty"], 1, "Lewis & Papadimitriou require (p, e, e) with p ∈ F."),
                new("In ((p, a, β), (q, γ)), what replaces β on the stack?", ["a", "γ", "q"], 1, "β is popped and γ is pushed in its place."),
                new("Which language needs a stack rather than only finite states?", ["Strings ending in bb", "aⁿbⁿ", "Strings with an even number of a's"], 1, "Matching each a with a b needs unbounded counting.")
            ],
            "pda"),

        new("tm", 7, "Turing Machines", "tape",
            "A finite control with an unbounded tape: the model of an algorithm.",
            "A Turing machine reads and writes on a tape that is unbounded to the right, moving its head one cell at a time. With this memory it can carry out any algorithm. It either halts with an answer or may run forever.",
            [
                new("The quintuple",
                [
                    "A Turing machine is M = (K, Σ, δ, s, H). Σ contains the blank ⊔ and the left end ▷, H is the set of halting states, and δ : (K − H) × Σ → K × (Σ ∪ {←, →}).",
                    "Each step either writes a symbol on the scanned cell or moves the head left or right. On ▷ the machine must move right."
                ], new("Tape at the start", ["▷ ⊔ a a b b ⊔ ⊔ ...", "  ^ the head starts on the blank before w"])),
                new("Deciding a language",
                [
                    "To decide a language, use halting states y and n: halt in y to accept and in n to reject, on every input.",
                    "ProfAlan labels arrows σ/b to write b, and σ/→ or σ/← to move."
                ], new("Marking aⁿbⁿ", ["Mark the leftmost a as X", "Move right to the first b and mark it Y", "Return left and repeat", "Accept when only X's and Y's remain"]))
            ],
            [
                new("What does a Turing machine do in one step?", ["Write a symbol or move the head", "Read the whole input", "Push onto a stack"], 0, "δ gives either a symbol to write or a direction ← or →."),
                new("What must the machine do when it scans ▷?", ["Halt", "Move right", "Write ⊔"], 1, "The left end marker keeps the head on the tape, so δ(q, ▷) must move →."),
                new("A decider must...", ["halt on every input", "halt only on accepted inputs", "never halt"], 0, "Deciders always halt, in y or n.")
            ],
            "tm")
    ];

    public static Tutorial? Find(string slug) => All.FirstOrDefault(t => t.Slug == slug);
}
