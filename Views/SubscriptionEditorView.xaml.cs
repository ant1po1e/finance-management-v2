using System.Windows.Controls;

namespace TabunganCeritanya.Views;

public partial class SubscriptionEditorView : UserControl
{
    public SubscriptionEditorView()
    {
        InitializeComponent();

        Loaded += (_, _) =>
        {
            NameBox.Focus();
            NameBox.SelectAll();
        };
    }
}
