using BuisnessLogic;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Diagnostics;

namespace Nightlight;

public partial class LoopArrayCell : ObservableObject
{
    public int Index { get; }
    [ObservableProperty] private string valueText;
    [ObservableProperty] private bool isCurrent;
    [ObservableProperty] private bool isLast;
    [ObservableProperty] private bool isProcessed;
    public LoopArrayCell(int index, int value) { Index = index; valueText = value.ToString(); }
}

public partial class LoopViewModel : ObservableObject
{
    public string Title => "Циклы под микроскопом";
    public string[] Modes { get; } = new[] { "PrefixSum — сумма", "Count > T — счётчик", "PrefixMax — максимум" };
    public ObservableCollection<LoopArrayCell> Cells { get; } = new();
    public ObservableCollection<string> Log { get; } = new();
    public ObservableCollection<LoopCondition> Conditions { get; } = new();
    public ObservableCollection<WpStep> Trace { get; } = new();
    private LoopMode Mode => SelectedMode switch
    {
        1 => LoopMode.CountGreaterThanT,
        2 => LoopMode.PrefixMax,
        _ => LoopMode.PrefixSum
    };
    private readonly LoopVerifier _verifier = new();
    private LoopExecutor? _executor;
    private bool _stopRequested;
    [ObservableProperty] private int selectedMode;
    [ObservableProperty] private string lengthText = "6";
    [ObservableProperty] private string minText = "-10";
    [ObservableProperty] private string maxText = "10";
    [ObservableProperty] private string thresholdText = "3";
    [ObservableProperty] private int j;
    [ObservableProperty] private int res;
    [ObservableProperty] private int variantT;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(ProgressMaximum))] private int initialT;
    public int ProgressMaximum => Math.Max(1, InitialT);
    [ObservableProperty] private bool? invBefore;
    [ObservableProperty] private bool? invAfter;
    [ObservableProperty] private bool? postHolds;
    [ObservableProperty] private bool? variantHolds;
    [ObservableProperty] private string invariantFormula = "";
    [ObservableProperty] private string invariantHuman = "";
    [ObservableProperty] private string pre = "";
    [ObservableProperty] private string post = "";
    [ObservableProperty] private string postHuman = "";
    [ObservableProperty] private string guard = "";
    [ObservableProperty] private string body = "";
    [ObservableProperty] private string variantFormula = "";
    [ObservableProperty] private string wpFormula = "";
    [ObservableProperty] private string wpHuman = "";
    [ObservableProperty] private string error = "";
    [ObservableProperty] private string status = "";
    [ObservableProperty, NotifyPropertyChangedFor(nameof(IsNotRunning)), NotifyPropertyChangedFor(nameof(CanStep))]
    private bool isRunning;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(CanStep))] private bool finished;
    public bool IsNotRunning => !IsRunning;
    public bool CanStep => !IsRunning && !Finished;

    public LoopViewModel()
    {
        SetCells(new[] { 4, -2, 7, 3, 9, 1 });
        Describe();
        Prepare();
    }

    partial void OnSelectedModeChanged(int value)
    {
        if (value < 0 || value > 2) return;
        Describe(); Invalidate();
    }
    partial void OnThresholdTextChanged(string value) => Invalidate();

    private void Describe()
    {
        var d = _verifier.Describe(Mode);
        Pre = d.pre; InvariantFormula = d.inv; InvariantHuman = d.invHuman;
        Post = d.post; PostHuman = d.postHuman; Guard = d.guard;
        VariantFormula = d.variant; Body = d.body;
    }

    private void SetCells(int[] values)
    {
        foreach (var old in Cells) old.PropertyChanged -= CellChanged;
        Cells.Clear();
        for (int i = 0; i < values.Length; i++)
        {
            var cell = new LoopArrayCell(i, values[i]);
            cell.PropertyChanged += CellChanged;
            Cells.Add(cell);
        }
        Invalidate();
    }
    private void CellChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(LoopArrayCell.ValueText)) Invalidate();
    }
    private void Invalidate()
    {
        _executor = null; Finished = false; Error = "";
        J = 0; Res = 0; VariantT = 0; InitialT = 0;
        InvBefore = InvAfter = PostHolds = VariantHolds = null;
        Log.Clear(); Conditions.Clear(); Trace.Clear(); WpFormula = WpHuman = "";
        foreach (var cell in Cells) { cell.IsCurrent = cell.IsLast = cell.IsProcessed = false; }
        Status = "Данные изменены. Нажмите «Сброс», «Шаг» или «Пуск».";
    }
    private bool TryInput(out int[] values, out int threshold)
    {
        values = new int[Cells.Count]; threshold = 0; Error = "";
        if (Mode == LoopMode.CountGreaterThanT && !int.TryParse(ThresholdText, out threshold))
        { Error = "Порог T должен быть целым числом."; return false; }
        if (Mode == LoopMode.PrefixMax && values.Length == 0)
        { Error = "Для максимума требуется хотя бы один элемент."; return false; }
        for (int i = 0; i < values.Length; i++)
            if (!int.TryParse(Cells[i].ValueText, out values[i]) || values[i] < -1_000_000 || values[i] > 1_000_000)
            { Error = $"a[{i}]: введите целое число от −1 000 000 до 1 000 000."; return false; }
        return true;
    }
    [RelayCommand] private void Generate()
    {
        if (IsRunning) return;
        if (!int.TryParse(LengthText, out int n) || n < 0 || n > 200 ||
            !int.TryParse(MinText, out int min) || !int.TryParse(MaxText, out int max) ||
            min < -1_000_000 || max > 1_000_000 || min > max)
        { Error = "Длина: 0–200; границы: −1 000 000…1 000 000; минимум ≤ максимум."; return; }
        if (Mode == LoopMode.PrefixMax && n == 0) { Error = "Для максимума длина должна быть больше нуля."; return; }
        SetCells(Enumerable.Range(0, n).Select(_ => Random.Shared.Next(min, max + 1)).ToArray());
        Prepare();
    }
    [RelayCommand] private void Reset()
    {
        if (IsRunning) return;
        Invalidate(); Prepare();
    }
    private bool Prepare()
    {
        if (_executor != null) return true;
        if (!TryInput(out var values, out int threshold)) return false;
        _executor = new LoopExecutor(Mode, values, threshold);
        J = _executor.J; Res = _executor.Res; VariantT = values.Length - J;
        InitialT = VariantT;
        InvBefore = _executor.InvBefore(); InvAfter = null;
        Debug.Assert(InvBefore == true);
        Log.Add($"Инициализация: j={J}, res={Res}, t={VariantT}");
        Finished = J >= values.Length;
        PostHolds = Finished ? LoopEvaluator.PostHolds(Mode, values, J, Res, threshold) : null;
        Status = Finished ? "Цикл завершён без итераций." : "Готово к выполнению.";
        Highlight(-1);
        VerifyCore(values, threshold);
        return true;
    }
    private void Highlight(int last)
    {
        foreach (var cell in Cells)
        {
            cell.IsProcessed = cell.Index < J;
            cell.IsLast = cell.Index == last;
            cell.IsCurrent = !Finished && cell.Index == J;
        }
    }
    private void StepCore()
    {
        if (_executor == null || Finished) return;
        int previous = VariantT;
        Debug.Assert(_executor.InvBefore(), "Инвариант до шага");
        var s = _executor.Step();
        J = s.J; Res = s.Res; VariantT = s.VariantT;
        InvBefore = s.InvBeforeHolds; InvAfter = s.InvAfterHolds;
        VariantHolds = VariantT >= 0 && VariantT < previous;
        Debug.Assert(s.InvBeforeHolds, "Инвариант до шага");
        Debug.Assert(s.InvAfterHolds, "Инвариант после шага");
        Debug.Assert(VariantHolds == true, "Вариант должен строго убывать и быть неотрицательным");
        Finished = s.IsFinished; PostHolds = Finished ? s.PostHolds : null;
        Log.Add($"a[{s.ChangedIndex}]: j={J}, res={Res}; t: {previous} → {VariantT}; Inv до={InvBefore}, после={InvAfter}");
        Highlight(s.ChangedIndex);
        Status = Finished ? "Цикл завершён." : "Шаг выполнен.";
    }
    [RelayCommand] private void Step()
    {
        if (!IsRunning && Prepare()) StepCore();
    }
    [RelayCommand] private async Task RunAsync()
    {
        if (IsRunning || !Prepare() || Finished) return;
        IsRunning = true; _stopRequested = false;
        try
        {
            while (!Finished && !_stopRequested)
            {
                StepCore();
                if (!Finished) await Task.Delay(250);
            }
            if (!Finished) Status = "Выполнение приостановлено.";
        }
        finally { IsRunning = false; }
    }
    [RelayCommand] private void Stop() => _stopRequested = true;
    [RelayCommand] private void Verify()
    {
        if (IsRunning || !TryInput(out var values, out int threshold)) return;
        VerifyCore(values, threshold);
    }
    private void VerifyCore(int[] values, int threshold)
    {
        Conditions.Clear(); Trace.Clear(); WpFormula = WpHuman = "";
        var result = _verifier.Verify(Mode, values, threshold);
        if (!result.IsSuccess) { WpHuman = "Ошибка расчёта wp: " + result.ErrorMessage; return; }
        WpFormula = result.WpBodyInv;
        WpHuman = result.Conditions.FirstOrDefault(c => c.Name == "Сохранение")?.Human ?? "";
        foreach (var item in result.Conditions) Conditions.Add(item);
        foreach (var item in result.WpTrace) Trace.Add(item);
    }
}
