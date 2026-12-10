using CommunityToolkit.Mvvm.Input;
using Nightlight.ViewModels;

namespace Nightlight;

public partial class MainViewModel
{
    private LoopViewModel? _loopViewModel;
    public LoopViewModel Loop => _loopViewModel ??= new LoopViewModel();
    public bool IsLoopSelected => SelectedOperation is LoopViewModel;

    // Раздельные прокси для ListBox: снятие выбора в одном списке не сбрасывает другой.
    public object? SelectedLr1
    {
        get => OperationsLr1.Contains(SelectedOperation) ? SelectedOperation : null;
        set { if (value is not null && OperationsLr1.Contains(value)) SelectedOperation = value; }
    }

    public object? SelectedLr2
    {
        get => OperationsLr2.Contains(SelectedOperation) ? SelectedOperation : null;
        set { if (value is not null && OperationsLr2.Contains(value)) SelectedOperation = value; }
    }

    [RelayCommand]
    private void ShowLoops() => SelectedOperation = Loop;

    private BooleanLogicViewModel? _booleanLogic;
    public bool IsBooleanLogicSelected => SelectedOperation is BooleanLogicViewModel;
    public bool IsAnalysisSelected => IsLoopSelected || IsBooleanLogicSelected;
    [RelayCommand]
    private void ShowBooleanLogic() => SelectedOperation = _booleanLogic ??= new BooleanLogicViewModel();

    partial void OnSelectedOperationChanged(object value)
    {
        if (value is not LoopViewModel && _loopViewModel?.IsRunning == true)
            _loopViewModel.StopCommand.Execute(null);
        OnPropertyChanged(nameof(IsLoopSelected));
        OnPropertyChanged(nameof(IsBooleanLogicSelected));
        OnPropertyChanged(nameof(IsAnalysisSelected));
        OnPropertyChanged(nameof(SelectedLr1));
        OnPropertyChanged(nameof(SelectedLr2));
    }
}
