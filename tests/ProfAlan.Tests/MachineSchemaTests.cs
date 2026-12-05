namespace ProfAlan.Tests;

public class MachineSchemaTests
{
    private static IEnumerable<string> AllStrings(int maxLength)
    {
        var layer = new List<string> { "" };
        for (var n = 0; n <= maxLength; n++)
        {
            foreach (var w in layer) yield return w;
            layer = layer.SelectMany(w => new[] { w + "a", w + "b" }).ToList();
        }
    }

    public static TheoryData<PatternRelation, string, bool> Languages()
    {
        var data = new TheoryData<PatternRelation, string, bool>();
        foreach (var relation in Enum.GetValues<PatternRelation>())
        {
            foreach (var pattern in new[] { "a", "aaa", "aba", "abb", "bab" })
            {
                data.Add(relation, pattern, false);
                data.Add(relation, pattern, true);
            }
        }
        return data;
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public void Dfa_and_turing_machine_agree_with_the_definition(PatternRelation relation, string pattern, bool negated)
    {
        var language = new PatternLanguage(relation, pattern, negated);
        var dfa = PatternMachines.Dfa(language);
        var tm = PatternMachines.TuringMachine(language);

        Assert.DoesNotContain(new DfaEngine(dfa).Validate(), i => i.Severity == IssueSeverity.Error);
        Assert.DoesNotContain(MachineEngines.For(tm).Validate(), i => i.Severity == IssueSeverity.Error);

        foreach (var w in AllStrings(7))
        {
            var expected = language.Contains(w);
            Assert.True(expected == new DfaEngine(dfa).Run(w).Accepted, $"DFA for '{language.Describe()}' on '{w}'");
            var run = MachineEngines.For(tm).Run(w);
            Assert.True((expected ? Verdict.Accepted : Verdict.Rejected) == run.Verdict, $"TM for '{language.Describe()}' on '{w}' gave {run.Verdict}");
            Assert.True((expected ? "Y" : "N") == run.Path[^1].Tape.Trim('#'), $"TM for '{language.Describe()}' on '{w}' left {run.Path[^1].Tape}");
            var fromDfa = MachineEngines.For(DfaConversions.ToTuringMachine(ProfAlan.Domain.Regular.Dfa.FromAutomaton(dfa))).Run(w);
            Assert.True((expected ? "Y" : "N") == fromDfa.Path[^1].Tape.Trim('#'), $"DFA-built TM for '{language.Describe()}' on '{w}' left {fromDfa.Path[^1].Tape}");
        }
    }

    [Fact]
    public void Starts_on_the_blank_after_the_input_and_leaves_y()
    {
        var tm = PatternMachines.TuringMachine(new PatternLanguage(PatternRelation.StartsWith, "aaa", false));
        var result = MachineEngines.For(tm).Run("aaab");
        Assert.Equal("#aaab#", result.Path[0].Tape);
        Assert.Equal(5, result.Path[0].Head);
        Assert.Equal("Y", result.Path[^1].Tape.Trim('#'));
    }

    [Theory]
    [InlineData("SL", "ab", "ab#")]
    [InlineData("SR", "ab", "##ab#")]
    [InlineData("C", "ab", "#ab#ab#")]
    [InlineData("E", "ab", "####")]
    public void Library_machines_transform_the_tape(string machine, string input, string expectedTape)
    {
        var m = new Automaton
        {
            Kind = MachineKind.Turing,
            IsMachineSchema = true,
            Alphabet = ['a', 'b'],
            States = [new StateNode { Name = "m0", Machine = machine, IsInitial = true }]
        };
        var last = MachineEngines.For(m).Run(input).Path[^1];
        Assert.Equal(expectedTape, last.Tape.TrimEnd('#').PadRight(expectedTape.Length, '#'));
    }

    [Fact]
    public void Flags_two_arrows_for_the_same_symbol()
    {
        var m = new Automaton
        {
            Kind = MachineKind.Turing,
            IsMachineSchema = true,
            Alphabet = ['a', 'b'],
            States =
            [
                new StateNode { Name = "m0", Machine = "R", IsInitial = true },
                new StateNode { Name = "m1", Machine = "Y" },
                new StateNode { Name = "m2", Machine = "N" }
            ],
            Transitions =
            [
                new TransitionRule { From = "m0", To = "m1", Read = "a" },
                new TransitionRule { From = "m0", To = "m2", Read = "a,b" }
            ]
        };
        Assert.Contains(MachineEngines.For(m).Validate(), i => i.Severity == IssueSeverity.Error);
    }

    [Theory]
    [InlineData("R#EYR", "R# E Y R")]
    [InlineData("L# R", "L# R")]
    [InlineData("E Ⓝ R", "E N R")]
    public void Normalizes_machine_text(string text, string expected) =>
        Assert.Equal(expected, MachineSchema.Normalize(text));
}

public class BasicMachineLibraryTests
{
    public static TheoryData<string> Tokens()
    {
        var data = new TheoryData<string>();
        foreach (var reference in BasicMachineLibrary.All) data.Add(reference.Token);
        return data;
    }

    [Theory]
    [MemberData(nameof(Tokens))]
    public void Diagram_built_from_primitives_matches_the_basic_machine(string token)
    {
        var reference = BasicMachineLibrary.All.First(r => r.Token == token);
        var built = reference.Build();
        var basic = new Automaton
        {
            Kind = MachineKind.Turing,
            IsMachineSchema = true,
            Alphabet = ['a', 'b'],
            States = [new StateNode { Name = "m0", Machine = token, IsInitial = true }]
        };

        foreach (var w in new[] { "", "a", "b", "ab", "ba", "aab", "abba", "babab" })
        {
            var expected = MachineEngines.For(basic).Run(w).Path[^1];
            var actual = MachineEngines.For(built).Run(w).Path[^1];
            Assert.True(expected.Tape.TrimEnd('#') == actual.Tape.TrimEnd('#') && expected.Head == actual.Head,
                $"{token} on '{w}': expected {expected.Tape}@{expected.Head}, built gave {actual.Tape}@{actual.Head}");
        }
    }
}

public class PatternRepresentationTests
{
    private static IEnumerable<string> AllStrings(int maxLength)
    {
        var layer = new List<string> { "" };
        for (var n = 0; n <= maxLength; n++)
        {
            foreach (var w in layer) yield return w;
            layer = layer.SelectMany(w => new[] { w + "a", w + "b" }).ToList();
        }
    }

    [Theory]
    [MemberData(nameof(MachineSchemaTests.Languages), MemberType = typeof(MachineSchemaTests))]
    public void Every_representation_matches_the_definition(PatternRelation relation, string pattern, bool negated)
    {
        var language = new PatternLanguage(relation, pattern, negated);
        var regex = ProfAlan.Domain.Regular.EpsilonNfa.FromRegex(ProfAlan.Domain.Regular.RegexParser.Parse(PatternMachines.Regex(language)));
        var grammar = ProfAlan.Domain.Grammars.ContextFreeGrammar.Parse(PatternMachines.Grammar(language));
        var nfa = new NfaEngine(PatternMachines.Nfa(language));
        var pda = new PdaEngine(PatternMachines.Pda(language));

        foreach (var w in AllStrings(6))
        {
            var expected = language.Contains(w);
            Assert.True(expected == regex.Accepts(w), $"regex {PatternMachines.Regex(language)} on '{w}'");
            Assert.True(expected == ProfAlan.Domain.Grammars.EarleyRecognizer.Accepts(grammar, w), $"grammar for {language.Describe()} on '{w}'");
            Assert.True(expected == nfa.Run(w).Accepted, $"NFA for {language.Describe()} on '{w}'");
            Assert.True(expected == pda.Run(w).Accepted, $"PDA for {language.Describe()} on '{w}'");
        }
    }
}

public class SchemaNotationTests
{
    [Theory]
    [InlineData("R²#", "R# R#")]
    [InlineData("R^2#", "R# R#")]
    [InlineData("R#²", "R# R#")]
    [InlineData("L^3", "L L L")]
    [InlineData("# R²# σ L²# σ", "# R# R# σ L# L# σ")]
    public void Reads_powers_as_repeated_machines(string text, string expected)
    {
        Assert.True(MachineSchema.TryParse(text, out var machines, out _));
        Assert.Equal(expected, string.Join(" ", machines.Select(m => m.Token)));
    }

    [Theory]
    [InlineData("R# R#", "R²#")]
    [InlineData("L L L E", "L³ E")]
    [InlineData("R R# R#", "R R²#")]
    public void Prints_repeated_moves_as_powers(string text, string expected) =>
        Assert.Equal(expected, MachineSchema.Normalize(text));

    [Fact]
    public void Sigma_arrow_remembers_the_scanned_symbol()
    {
        // > L# R --σ--> R# σ: writes the first symbol of w again on the # after w.
        var m = new Automaton
        {
            Kind = MachineKind.Turing,
            IsMachineSchema = true,
            Alphabet = ['a', 'b'],
            States =
            [
                new StateNode { Name = "m0", Machine = "L# R", IsInitial = true },
                new StateNode { Name = "m1", Machine = "R# σ" }
            ],
            Transitions = [new TransitionRule { From = "m0", To = "m1", Read = "σ" }]
        };
        Assert.DoesNotContain(MachineEngines.For(m).Validate(), i => i.Severity == IssueSeverity.Error);
        Assert.Equal("#bab", MachineEngines.For(m).Run("ba").Path[^1].Tape.TrimEnd('#'));
        Assert.Equal("##", MachineEngines.For(m).Run("").Path[^1].Tape.TrimEnd('#').PadRight(2, '#'));
    }
}
