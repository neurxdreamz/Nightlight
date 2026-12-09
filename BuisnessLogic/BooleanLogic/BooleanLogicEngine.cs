using System.Numerics;
namespace BuisnessLogic.BooleanLogic;

public sealed class BooleanLogicEngine
{
    private sealed record Compiled(IReadOnlyList<BooleanToken> Tokens, IReadOnlyList<BooleanToken> Rpn, IReadOnlyList<BooleanToken> Basis, string[] Variables);
    private static Compiled Compile(string formula)
    {
        var tokens = BooleanLexer.Tokenize(formula); var rpn = BooleanParser.Parse(tokens); var basis = BooleanRewriter.Rewrite(rpn);
        var vars = tokens.Where(t => t.Kind == TokenKind.Variable).Select(t => t.Text).Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        TruthTableBuilder.ValidateVariables(vars);
        return new(tokens, rpn, basis, vars);
    }
    private static string Text(IEnumerable<BooleanToken> tokens) => string.Join(" ", tokens.Where(t => t.Kind != TokenKind.End).Select(t => t.Text));
    private static BooleanResult Result(TruthTable table, Compiled? c = null) => new(table, NormalFormBuilder.Build(table), c == null ? "" : Text(c.Tokens), c == null ? "" : Text(c.Rpn), c == null ? "" : Text(c.Basis), c == null ? "" : BooleanRewriter.ToInfix(c.Basis), string.Concat(table.Rows.Reverse().Select(r => r.Result ? "1" : "0")));
    public BooleanResult AnalyzeFormula(string formula)
    {
        var c = Compile(formula);
        return Result(TruthTableBuilder.Build(c.Variables, v => BooleanEvaluator.Evaluate(c.Basis, v)), c);
    }
    public BooleanResult AnalyzeNumber(int variableCount, BigInteger number, IReadOnlyList<string>? variables = null) => Result(TruthTableBuilder.FromNumber(variableCount, number, variables));
    public ComparisonResult Compare(string first, string second) => Compare(FunctionInput.ByFormula(first), FunctionInput.ByFormula(second));
    public ComparisonResult Compare(FunctionInput first, FunctionInput second)
    {
        var a = Prepare(first); var b = Prepare(second);
        return BooleanFunctionComparer.Compare(a.Variables, a.Evaluate, b.Variables, b.Evaluate);
    }
    public ComparisonResult Compare(TruthTable first, TruthTable second) => BooleanFunctionComparer.Compare(first.Variables, AsFunction(first), second.Variables, AsFunction(second));
    private static Func<IReadOnlyDictionary<string, bool>, bool> AsFunction(TruthTable table) => values =>
    {
        int t = 0; foreach (var v in table.Variables) t = 2 * t + (values[v] ? 1 : 0);
        return table.Rows[t].Result;
    };
    private static (IReadOnlyList<string> Variables, Func<IReadOnlyDictionary<string, bool>, bool> Evaluate) Prepare(FunctionInput input)
    {
        if (input.Formula is not null) { var c = Compile(input.Formula); return (c.Variables, v => BooleanEvaluator.Evaluate(c.Basis, v)); }
        var table = TruthTableBuilder.FromNumber(input.VariableCount, input.Number, input.Variables);
        return (table.Variables, AsFunction(table));
    }
}
