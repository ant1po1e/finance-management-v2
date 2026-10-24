using TabunganCeritanya.ViewModels;

namespace TabunganCeritanya.Services;

public sealed class DialogService : ViewModelBase
{
    private DialogViewModel? _current;

    public DialogViewModel? Current
    {
        get => _current;
        private set
        {
            if (Set(ref _current, value))
                OnPropertyChanged(nameof(IsOpen));
        }
    }

    public bool IsOpen => _current is not null;

    public async Task<bool> ShowAsync(DialogViewModel dialog)
    {
        Current = dialog;

        try
        {
            return await dialog.Result;
        }
        finally
        {
            Current = null;
        }
    }

    public Task<bool> ConfirmAsync(string title, string message, string confirmText = "Yes", bool isDanger = false) =>
        ShowAsync(new MessageDialogViewModel(title, message, confirmText, "Cancel", isDanger, showCancel: true));

    public Task AlertAsync(string title, string message) =>
        ShowAsync(new MessageDialogViewModel(title, message, "OK", "", false, showCancel: false));
}
