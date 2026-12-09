using System.Numerics;
namespace BuisnessLogic.BooleanLogic;

public static class TruthTableBuilder
{
    public const int MaxVariables = 10;
    public static string[] DefaultVariables(int n)
    {
        if (n < 0 || n > MaxVariables) throw new ArgumentOutOfRangeException(nameof(n), "Допускается от 0 до 10 переменных.");
        return Enumerable.Range(0, n).Select(i => i < 3 ? new[] { "p", "q", "r" }[i] : $"x{i + 1}").ToArray();
    }
    public static void ValidateVariables(IReadOnlyList<string> vars)
    {
        if (vars.Count > MaxVariables) throw new FormatException("Максимум 10 переменных: таблица растёт как 2^n.");
        if (vars.Distinct(StringComparer.Ordinal).Count() != vars.Count) throw new FormatException("Имена переменных должны быть уникальными.");
        foreach (string v in vars)
        {
            var ts = BooleanLexer.Tokenize(v);
            if (ts.Count != 2 || ts[0].Kind != TokenKind.Variable || ts[0].Text != v) throw new FormatException($"Некорректное имя переменной: {v}");
        }
    }
    public static bool[] Bits(int t, int n) => Enumerable.Range(0, n).Select(i => (t & (1 << (n - i - 1))) != 0).ToArray();
    public static TruthTable Build(IReadOnlyList<string> vars, Func<IReadOnlyDictionary<string, bool>, bool> function)
    {
        ValidateVariables(vars);
        var rows = new List<TruthRow>(); BigInteger number = 0;
        for (int t = 0; t < (1 << vars.Count); t++)
        {
            bool[] bits = Bits(t, vars.Count);
            var values = vars.Select((v, i) => (v, bits[i])).ToDictionary(x => x.v, x => x.Item2, StringComparer.Ordinal);
            bool f = function(values);
            rows.Add(new(t, bits, f)); if (f) number |= BigInteger.One << t;
        }
        return new(vars.ToArray(), rows, number);
    }
    public static TruthTable FromNumber(int n, BigInteger number, IReadOnlyList<string>? variables = null)
    {
        var vars = variables ?? DefaultVariables(n);
        if (n < 0 || n > MaxVariables || vars.Count != n) throw new FormatException("Число переменных должно быть от 0 до 10 и совпадать с их списком.");
        ValidateVariables(vars);
        if (number < 0 || number >= (BigInteger.One << (1 << n))) throw new FormatException("Номер должен принадлежать диапазону 0 … 2^(2^n) − 1.");
        var rows = Enumerable.Range(0, 1 << n).Select(t => new TruthRow(t, Bits(t, n), ((number >> t) & BigInteger.One) != 0)).ToArray();
        return new(vars.ToArray(), rows, number);
    }
}
