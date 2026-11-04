using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using TabunganCeritanya.ViewModels;

namespace TabunganCeritanya.Controls;

public partial class PinPad : UserControl
{
    public PinPad()
    {
        InitializeComponent();

        Loaded += (_, _) => Focus();
        IsVisibleChanged += OnIsVisibleChanged;
    }

    private void OnIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is true)
            Dispatcher.BeginInvoke(new Action(() => Focus()), DispatcherPriority.Input);
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);

        if (DataContext is not PinEntryViewModel entry) return;

        string? digit = null;

        if (e.Key >= Key.D0 && e.Key <= Key.D9 && Keyboard.Modifiers == ModifierKeys.None)
            digit = ((int)e.Key - (int)Key.D0).ToString();
        else if (e.Key >= Key.NumPad0 && e.Key <= Key.NumPad9)
            digit = ((int)e.Key - (int)Key.NumPad0).ToString();

        if (digit is not null)
        {
            entry.DigitCommand.Execute(digit);
            e.Handled = true;
        }
        else if (e.Key == Key.Back)
        {
            entry.BackspaceCommand.Execute(null);
            e.Handled = true;
        }
    }
}
