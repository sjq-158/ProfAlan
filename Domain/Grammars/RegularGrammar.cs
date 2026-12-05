using ProfAlan.Domain.Regular;

namespace ProfAlan.Domain.Grammars;

public static class RegularGrammar
{
    private const string Letters = "ABCDFGHIJKLMNOPQRTUVWXYZ";

    public static string FromDfa(Dfa dfa)
    {
        var dead = dfa.DeadStates();
        // L is empty: S → aS never finishes a derivation.
        if (dead.Contains(dfa.Start)) return $"S → {dfa.Alphabet[0]}S";

        var names = new Dictionary<int, char> { [dfa.Start] = 'S' };
        var order = new List<int> { dfa.Start };
        for (var i = 0; i < order.Count; i++)
        {
            foreach (var c in dfa.Alphabet)
            {
                var next = dfa.Next(order[i], c);
                if (dead.Contains(next) || names.ContainsKey(next)) continue;
                if (names.Count > Letters.Length) throw new InvalidOperationException("The DFA has too many states for single-letter variables.");
                names[next] = Letters[names.Count - 1];
                order.Add(next);
            }
        }

        var lines = order.Select(q =>
        {
            var bodies = dfa.Alphabet.Where(c => !dead.Contains(dfa.Next(q, c))).Select(c => $"{c}{names[dfa.Next(q, c)]}").ToList();
            if (dfa.Accepting.Contains(q)) bodies.Add("e");
            return $"{names[q]} → {string.Join(" | ", bodies)}";
        });
        return string.Join("\n", lines);
    }

    public static GrammarRule? FirstNonRegularRule(ContextFreeGrammar grammar) =>
        grammar.Rules.FirstOrDefault(r =>
        {
            var variables = r.Body.Count(ContextFreeGrammar.IsVariable);
            return variables > 1 || (variables == 1 && !ContextFreeGrammar.IsVariable(r.Body[^1]));
        });
}
