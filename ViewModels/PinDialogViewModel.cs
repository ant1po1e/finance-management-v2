using TabunganCeritanya.Services;

namespace TabunganCeritanya.ViewModels;

public enum PinDialogMode
{
    Set,
    Change,
    Remove
}

public sealed class PinDialogViewModel : DialogViewModel
{
    private enum Step
    {
        Current,
        New,
        Confirm
    }

    private readonly SecurityService _security;
    private readonly PinDialogMode _mode;

    private Step _step;
    private string _newPin = "";
    private string _prompt = "";
    private string? _error;

    public PinDialogViewModel(SecurityService security, PinDialogMode mode)
    {
        _security = security;
        _mode = mode;

        Title = mode switch
        {
            PinDialogMode.Set => "Set PIN",
            PinDialogMode.Change => "Change PIN",
            _ => "Remove PIN"
        };

        Entry.Completed += OnCompleted;
        Entry.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(PinEntryViewModel.Pin) && Entry.Pin.Length > 0)
                Error = null;
        };

        GoTo(mode == PinDialogMode.Set ? Step.New : Step.Current);
    }

    public PinEntryViewModel Entry { get; } = new();

    public string Prompt
    {
        get => _prompt;
        private set => Set(ref _prompt, value);
    }

    public string? Error
    {
        get => _error;
        private set => Set(ref _error, value);
    }

    private void GoTo(Step step)
    {
        _step = step;

        Prompt = step switch
        {
            Step.Current => _mode == PinDialogMode.Remove
                ? "Enter your current PIN to remove it"
                : "Enter your current PIN",
            Step.New => $"Enter a new {SecurityService.PinLength}-digit PIN",
            _ => "Confirm your new PIN"
        };

        Entry.Clear();
    }

    private void OnCompleted(string pin)
    {
        switch (_step)
        {
            case Step.Current:
                if (!_security.Verify(pin))
                {
                    Error = "Incorrect PIN. Try again.";
                    Entry.Clear();
                    return;
                }

                if (_mode == PinDialogMode.Remove)
                {
                    _security.RemovePin();
                    Close(true);
                    return;
                }

                Error = null;
                GoTo(Step.New);
                break;

            case Step.New:
                _newPin = pin;
                Error = null;
                GoTo(Step.Confirm);
                break;

            default:
                if (pin != _newPin)
                {
                    Error = "PINs do not match. Start again.";
                    GoTo(Step.New);
                    return;
                }

                _security.SetPin(pin);
                Close(true);
                break;
        }
    }
}
