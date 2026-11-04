using TabunganCeritanya.Services;

namespace TabunganCeritanya.ViewModels;

public sealed class LockViewModel : ViewModelBase
{
    private readonly SecurityService _security;

    private bool _isLocked;
    private string? _error;

    public LockViewModel(SecurityService security)
    {
        _security = security;
        _isLocked = security.HasPin;

        Entry.Completed += OnCompleted;
        Entry.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(PinEntryViewModel.Pin) && Entry.Pin.Length > 0)
                Error = null;
        };
    }

    public PinEntryViewModel Entry { get; } = new();

    public bool IsLocked
    {
        get => _isLocked;
        private set => Set(ref _isLocked, value);
    }

    public string? Error
    {
        get => _error;
        private set => Set(ref _error, value);
    }

    public void Lock()
    {
        if (!_security.HasPin) return;

        Entry.Clear();
        Error = null;
        IsLocked = true;
    }

    private void OnCompleted(string pin)
    {
        if (_security.Verify(pin))
        {
            Entry.Clear();
            Error = null;
            IsLocked = false;
            return;
        }

        Entry.Clear();
        Error = "Incorrect PIN. Try again.";
    }
}
