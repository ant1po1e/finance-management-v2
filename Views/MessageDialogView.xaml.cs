using System.Windows.Controls;

namespace TabunganCeritanya.Views;

public partial class MessageDialogView : UserControl
{
    public MessageDialogView()
    {
        InitializeComponent();
        Loaded += (_, _) => ConfirmButton.Focus();
    }
}
