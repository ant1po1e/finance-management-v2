using System.Windows.Input;
using TabunganCeritanya.Services;

namespace TabunganCeritanya.ViewModels;

public sealed class PinEntryViewModel : ViewModelBase
{
    private string _pin = "";

    public PinEntryViewModel()
    {
        DigitCommand = new RelayCommand(parameter => AddDigit(parameter as string));
        BackspaceCommand = new RelayCommand(Backspace);
    }

    public event Action<string>? Completed;

    public string Pin => _pin;

    public IReadOnlyList<bool> Dots =>
        Enumerable.Range(0, SecurityService.PinLength).Select(i => i < _pin.Length).ToList();

    public ICommand DigitCommand { get; }
    public ICommand BackspaceCommand { get; }

    public void Clear()
    {
        _pin = "";
        NotifyChanged();
    }

    private void AddDigit(string? digit)
    {
        if (digit is not { Length: 1 } || !char.IsDigit(digit[0])) return;
        if (_pin.Length >= SecurityService.PinLength) return;

        _pin += digit;
        NotifyChanged();

        if (_pin.Length == SecurityService.PinLength)
            Completed?.Invoke(_pin);
    }

    private void Backspace()
    {
        if (_pin.Length == 0) return;

        _pin = _pin[..^1];
        NotifyChanged();
    }

    private void NotifyChanged()
    {
        OnPropertyChanged(nameof(Pin));
        OnPropertyChanged(nameof(Dots));
    }
}
