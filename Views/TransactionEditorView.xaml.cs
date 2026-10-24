using System.Windows.Controls;

namespace TabunganCeritanya.Views;

public partial class TransactionEditorView : UserControl
{
    public TransactionEditorView()
    {
        InitializeComponent();

        Loaded += (_, _) =>
        {
            AmountBox.Focus();
            AmountBox.SelectAll();
        };
    }
}
