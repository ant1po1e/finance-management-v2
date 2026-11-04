using System.Windows.Input;
using TabunganCeritanya.ViewModels;

namespace TabunganCeritanya.Services;

public sealed class ToastService : ViewModelBase
{
    private string _message = "";
    private string? _actionText;
    private bool _isVisible;
    private Action? _action;
    private CancellationTokenSource? _cts;

    public ToastService()
    {
        ActionCommand = new RelayCommand(RunAction);
    }

    public string Message
    {
        get => _message;
        private set => Set(ref _message, value);
    }

    public string? ActionText
    {
        get => _actionText;
        private set
        {
            if (Set(ref _actionText, value))
                OnPropertyChanged(nameof(HasAction));
        }
    }

    public bool HasAction => !string.IsNullOrEmpty(_actionText);

    public bool IsVisible
    {
        get => _isVisible;
        private set => Set(ref _isVisible, value);
    }

    public ICommand ActionCommand { get; }

    public void Show(string message, string? actionText = null, Action? action = null, int durationMs = 0)
    {
        int duration = durationMs > 0 ? durationMs : action is null ? 2600 : 6000;
        _ = ShowAsync(message, actionText, action, duration);
    }

    private void RunAction()
    {
        var action = _action;
        _cts?.Cancel();
        _action = null;
        IsVisible = false;

        action?.Invoke();
    }

    private async Task ShowAsync(string message, string? actionText, Action? action, int durationMs)
    {
        _cts?.Cancel();
        var cts = _cts = new CancellationTokenSource();

        _action = action;
        ActionText = actionText;
        Message = message;
        IsVisible = true;

        try
        {
            await Task.Delay(durationMs, cts.Token);
            _action = null;
            IsVisible = false;
        }
        catch (TaskCanceledException)
        {
        }
    }
}
