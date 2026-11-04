using System.Windows.Input;
using TabunganCeritanya.ViewModels;

namespace TabunganCeritanya.Services;

public sealed class PrivacyService : ViewModelBase
{
    private readonly SettingsService _settings;
    private bool _isHidden;

    public PrivacyService(SettingsService settings)
    {
        _settings = settings;
        _isHidden = settings.Current.HideBalances;

        ToggleCommand = new RelayCommand(() => IsHidden = !IsHidden);
    }

    public bool IsHidden
    {
        get => _isHidden;
        set
        {
            if (!Set(ref _isHidden, value)) return;

            _settings.Current.HideBalances = value;
            _settings.Save();
        }
    }

    public ICommand ToggleCommand { get; }
}
