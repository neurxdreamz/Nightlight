using System.Windows;
using System.Windows.Controls;

namespace Nightlight.Views;

public partial class LoopView : UserControl
{
    public LoopView() => InitializeComponent();

    // На широком экране показываем три колонки, на узком — две.
    // Перестановка визуальных элементов относится только к представлению.
    private void LoopView_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (MiddlePanel == null || RightPanel == null || WpCard == null) return;
        bool wide = e.NewSize.Width >= 1100;
        if (wide && MiddlePanel.Children.Contains(WpCard))
        {
            MiddlePanel.Children.Remove(WpCard);
            RightPanel.Children.Add(WpCard);
        }
        else if (!wide && RightPanel.Children.Contains(WpCard))
        {
            RightPanel.Children.Remove(WpCard);
            MiddlePanel.Children.Add(WpCard);
        }
        ThirdGap.Width = new GridLength(wide ? 14 : 0);
        ThirdColumn.Width = wide ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
    }
}
