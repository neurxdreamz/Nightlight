using System.Data;
using System.Numerics;
using System.Windows;
using BuisnessLogic.BooleanLogic;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Nightlight.ViewModels;

public partial class BooleanLogicViewModel : ObservableObject
{
    private readonly BooleanLogicEngine _engine = new();
    public string Title => "Логические функции";
    public IReadOnlyList<FormulaPreset> Presets => BooleanPresets.Formulas;
    public string[] InputKinds { get; } = ["Формула", "Номер"];
    [ObservableProperty] private string countText = "3";
    [ObservableProperty] private string numberText = "11";
    [ObservableProperty] private string formula = "(p | q) -> r";
    [ObservableProperty] private FormulaPreset? selectedPreset;
    [ObservableProperty] private string presetDescription = "p, q, r — логические переменные.";
    [ObservableProperty] private int firstKind;
    [ObservableProperty] private int secondKind;
    [ObservableProperty] private string firstText = BooleanPresets.EquivalentFirst;
    [ObservableProperty] private string secondText = BooleanPresets.EquivalentSecond;
    [ObservableProperty] private string firstCount = "3";
    [ObservableProperty] private string secondCount = "3";
    [ObservableProperty] private DataView? numberTable;
    [ObservableProperty] private DataView? formulaTable;
    [ObservableProperty] private DataView? comparisonTable;
    [ObservableProperty] private string numberDnf = "";
    [ObservableProperty] private string numberCnf = "";
    [ObservableProperty] private string numberInfo = "";
    [ObservableProperty] private string formulaDnf = "";
    [ObservableProperty] private string formulaCnf = "";
    [ObservableProperty] private string formulaInfo = "";
    [ObservableProperty] private string tokens = "";
    [ObservableProperty] private string rpn = "";
    [ObservableProperty] private string basisRpn = "";
    [ObservableProperty] private string basisFormula = "";
    [ObservableProperty] private string comparisonInfo = "";
    [ObservableProperty] private string numberError = "";
    [ObservableProperty] private string formulaError = "";
    [ObservableProperty] private string comparisonError = "";
    [ObservableProperty] private bool? equivalent;

    public BooleanLogicViewModel() { SelectedPreset = Presets[0]; AnalyzeNumber(); AnalyzeFormula(); Compare(); }
    partial void OnSelectedPresetChanged(FormulaPreset? value)
    { if (value != null) { Formula = value.Formula; PresetDescription = value.Description; AnalyzeFormula(); } }
    private static int Count(string s) => int.TryParse(s, out int n) ? n : throw new FormatException("Введите целое число переменных.");
    private static BigInteger Number(string s) => BigInteger.TryParse(s, out var n) ? n : throw new FormatException("Введите целый номер функции.");
    private static string Info(BooleanResult r) => $"n = {r.Table.Variables.Count}; строк: {r.Table.Rows.Count}; номер: {r.Table.Number}\nДвоичная запись: {r.BinaryNumber}\nСДНФ: {r.Forms.DnfTerms} конъюнктов, {r.Forms.DnfLiterals} литералов; СКНФ: {r.Forms.CnfClauses} дизъюнктов, {r.Forms.CnfLiterals} литералов.";
    private static DataTable Columns(IReadOnlyList<string> vars, params string[] results)
    {
        var dt = new DataTable(); dt.Columns.Add("№", typeof(int));
        foreach (var v in vars) dt.Columns.Add("x: " + v, typeof(int));
        foreach (var r in results) dt.Columns.Add(r, typeof(int)); return dt;
    }
    private static DataView Matrix(TruthTable t)
    {
        var dt = Columns(t.Variables, "F");
        foreach (var r in t.Rows) dt.Rows.Add(new object[] {r.Index}.Concat(r.Values.Select(v => (object)(v ? 1 : 0))).Append(r.Result ? 1 : 0).ToArray());
        return dt.DefaultView;
    }
    [RelayCommand] private void AnalyzeNumber()
    {
        NumberError = ""; NumberTable = null; NumberDnf = NumberCnf = NumberInfo = "";
        try { var r = _engine.AnalyzeNumber(Count(CountText), Number(NumberText)); NumberTable = Matrix(r.Table); NumberDnf = r.Forms.Dnf; NumberCnf = r.Forms.Cnf; NumberInfo = Info(r); }
        catch (Exception ex) { NumberError = ex.Message; }
    }
    [RelayCommand] private void AnalyzeFormula()
    {
        FormulaError = ""; FormulaTable = null; FormulaDnf = FormulaCnf = FormulaInfo = Tokens = Rpn = BasisRpn = BasisFormula = "";
        try { var r = _engine.AnalyzeFormula(Formula); FormulaTable = Matrix(r.Table); FormulaDnf = r.Forms.Dnf; FormulaCnf = r.Forms.Cnf; FormulaInfo = Info(r); Tokens = r.Tokens; Rpn = r.Rpn; BasisRpn = r.BasisRpn; BasisFormula = r.BasisFormula; }
        catch (Exception ex) { FormulaError = ex.Message; }
    }
    private static FunctionInput Input(int kind, string text, string n) => kind == 1 ? FunctionInput.ByNumber(Count(n),Number(text)) : FunctionInput.ByFormula(text);
    [RelayCommand] private void Compare()
    {
        ComparisonError = ""; ComparisonTable = null; ComparisonInfo = ""; Equivalent = null;
        try
        {
            var r = _engine.Compare(Input(FirstKind,FirstText,FirstCount),Input(SecondKind,SecondText,SecondCount));
            var dt = Columns(r.Variables, "F1", "F2");
            foreach (var row in r.Rows) dt.Rows.Add(new object[]{row.Index}.Concat(row.Values.Select(v => (object)(v ? 1 : 0))).Append(row.First ? 1 : 0).Append(row.Second ? 1 : 0).ToArray());
            ComparisonTable = dt.DefaultView; Equivalent = r.Equivalent;
            ComparisonInfo = r.Equivalent ? $"Эквивалентны: все {r.Rows.Count} наборов совпадают. Контр-слова нет." : $"Не эквивалентны. Первое контр-слово №{r.Counterexample!.Index}: {string.Join(", ", r.Variables.Select((v,i) => $"{v}={(r.Counterexample.Values[i]?1:0)}"))}; F1={(r.Counterexample.First?1:0)}, F2={(r.Counterexample.Second?1:0)}.";
        }
        catch (Exception ex) { ComparisonError = ex.Message; }
    }
    [RelayCommand] private void NumberPreset() { CountText = "3"; NumberText = "11"; AnalyzeNumber(); }
    [RelayCommand] private void EquivalencePreset() { FirstKind = SecondKind = 0; FirstText = BooleanPresets.EquivalentFirst; SecondText = BooleanPresets.EquivalentSecond; Compare(); }
    [RelayCommand] private void NightlightPreset() { FirstKind = SecondKind = 0; FirstText = BooleanPresets.NightlightFirst; SecondText = BooleanPresets.NightlightSecond; Compare(); }
    [RelayCommand] private void CounterexamplePreset() { FirstKind = SecondKind = 0; FirstText = "p | q"; SecondText = "p & q"; Compare(); }
    [RelayCommand] private void Copy(string? text) { if (!string.IsNullOrEmpty(text)) { try { Clipboard.SetText(text); } catch (Exception ex) { MessageBox.Show(ex.Message, "Буфер обмена"); } } }
}
