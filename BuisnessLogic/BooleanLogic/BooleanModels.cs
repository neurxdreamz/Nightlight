using System.Numerics;
namespace BuisnessLogic.BooleanLogic;
public sealed record TruthRow(int Index, IReadOnlyList<bool> Values, bool Result);
public sealed record TruthTable(IReadOnlyList<string> Variables, IReadOnlyList<TruthRow> Rows, BigInteger Number);
public sealed record NormalForms(string Dnf, string Cnf, int DnfTerms, int CnfClauses, int DnfLiterals, int CnfLiterals);
public sealed record BooleanResult(TruthTable Table, NormalForms Forms, string Tokens, string Rpn, string BasisRpn, string BasisFormula, string BinaryNumber);
public sealed record ComparisonRow(int Index, IReadOnlyList<bool> Values, bool First, bool Second);
public sealed record ComparisonResult(bool Equivalent, IReadOnlyList<string> Variables, IReadOnlyList<ComparisonRow> Rows, ComparisonRow? Counterexample);
// Формула либо номер функции. Для номера можно явно указать порядок переменных.
public sealed record FunctionInput(string? Formula, int VariableCount = 0, BigInteger Number = default, IReadOnlyList<string>? Variables = null)
{
    public static FunctionInput ByFormula(string formula) => new(formula);
    public static FunctionInput ByNumber(int n, BigInteger number, IReadOnlyList<string>? variables = null) => new(null, n, number, variables);
}
