using TabunganCeritanya.ViewModels;

namespace TabunganCeritanya.Services;

public sealed class ToastService : ViewModelBase
{
    private string _message = "";
    private bool _isVisible;
    private CancellationTokenSource? _cts;

    public string Message
    {
        get => _message;
        private set => Set(ref _message, value);
    }

    public bool IsVisible
    {
        get => _isVisible;
        private set => Set(ref _isVisible, value);
    }

    public void Show(string message, int durationMs = 2600) => _ = ShowAsync(message, durationMs);

    private async Task ShowAsync(string message, int durationMs)
    {
        _cts?.Cancel();
        var cts = _cts = new CancellationTokenSource();

        Message = message;
        IsVisible = true;

        try
        {
            await Task.Delay(durationMs, cts.Token);
            IsVisible = false;
        }
        catch (TaskCanceledException)
        {
        }
    }
}
