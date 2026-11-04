using System.Windows;

namespace TabunganCeritanya.Services;

public enum AppTheme
{
    Light,
    Dark
}

public sealed class ThemeService
{
    private readonly SettingsService _settings;
    private ResourceDictionary? _palette;

    public ThemeService(SettingsService settings) => _settings = settings;

    public AppTheme Current { get; private set; }

    public event EventHandler? ThemeChanged;

    public void Initialize()
    {
        var theme = Enum.TryParse<AppTheme>(_settings.Current.Theme, out var saved) ? saved : AppTheme.Light;
        Apply(theme, persist: false);
    }

    public void Apply(AppTheme theme, bool persist = true)
    {
        var palette = new ResourceDictionary
        {
            Source = new Uri($"pack://application:,,,/Resources/Themes/{theme}.xaml", UriKind.Absolute)
        };

        var merged = Application.Current.Resources.MergedDictionaries;
        if (_palette is not null) merged.Remove(_palette);

        merged.Add(palette);
        _palette = palette;
        Current = theme;

        if (persist)
        {
            _settings.Current.Theme = theme.ToString();
            _settings.Save();
        }

        ThemeChanged?.Invoke(this, EventArgs.Empty);
    }
}
