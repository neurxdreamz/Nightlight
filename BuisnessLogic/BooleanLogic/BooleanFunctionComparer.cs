namespace BuisnessLogic.BooleanLogic;

public static class BooleanFunctionComparer
{
    // Сравниваем на объединении имён, а не только на совпадающих размерах таблиц.
    public static ComparisonResult Compare(IReadOnlyList<string> firstVars, Func<IReadOnlyDictionary<string, bool>, bool> first, IReadOnlyList<string> secondVars, Func<IReadOnlyDictionary<string, bool>, bool> second)
    {
        string[] vars = firstVars.Concat(secondVars).Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        TruthTableBuilder.ValidateVariables(vars);
        var rows = new List<ComparisonRow>(); ComparisonRow? counter = null;
        for (int t = 0; t < (1 << vars.Length); t++)
        {
            var bits = TruthTableBuilder.Bits(t, vars.Length);
            var values = vars.Select((v, i) => (v, bits[i])).ToDictionary(x => x.v, x => x.Item2, StringComparer.Ordinal);
            var row = new ComparisonRow(t, bits, first(values), second(values)); rows.Add(row);
            if (row.First != row.Second && counter == null) counter = row;
        }
        return new(counter == null, vars, rows, counter);
    }
}
