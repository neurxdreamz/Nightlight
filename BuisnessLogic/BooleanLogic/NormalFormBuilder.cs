namespace BuisnessLogic.BooleanLogic;

public static class NormalFormBuilder
{
    public static NormalForms Build(TruthTable table)
    {
        var ones = table.Rows.Where(x => x.Result).ToArray(); var zeros = table.Rows.Where(x => !x.Result).ToArray();
        int n = table.Variables.Count;
        string Term(TruthRow row, bool dnf) => n == 0 ? (dnf ? "1" : "0") : "(" + string.Join(dnf ? " & " : " | ", table.Variables.Select((v, i) => row.Values[i] == dnf ? v : "!" + v)) + ")";
        string d = ones.Length == 0 ? "0" : string.Join(" | ", ones.Select(r => Term(r, true)));
        string c = zeros.Length == 0 ? "1" : string.Join(" & ", zeros.Select(r => Term(r, false)));
        return new(d, c, ones.Length, zeros.Length, ones.Length * n, zeros.Length * n);
    }
}
