using System.IO;
using System.Windows.Input;
using Microsoft.Data.Sqlite;
using TabunganCeritanya.Data;
using TabunganCeritanya.Helpers;
using TabunganCeritanya.Services;

namespace TabunganCeritanya.ViewModels;

public sealed class SettingsViewModel : PageViewModel
{
    private readonly ThemeService _theme;
    private readonly SecurityService _security;
    private readonly SettingsService _settings;
    private readonly BackupService _backup;
    private readonly FileDialogService _files;
    private readonly DialogService _dialogs;
    private readonly ToastService _toast;
    private readonly Database _database;
    private readonly Action _dataRestored;

    private string _monthlyBudgetText = "";

    public SettingsViewModel(ThemeService theme, SecurityService security, SettingsService settings,
        BackupService backup, FileDialogService files, DialogService dialogs, ToastService toast,
        Database database, Action dataRestored)
    {
        _theme = theme;
        _security = security;
        _settings = settings;
        _backup = backup;
        _files = files;
        _dialogs = dialogs;
        _toast = toast;
        _database = database;
        _dataRestored = dataRestored;

        _security.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(SecurityService.HasPin))
            {
                OnPropertyChanged(nameof(HasPin));
                OnPropertyChanged(nameof(PinStatusText));
            }
        };

        SetPinCommand = new AsyncRelayCommand(() => RunPinAsync(PinDialogMode.Set, "PIN lock enabled"));
        ChangePinCommand = new AsyncRelayCommand(() => RunPinAsync(PinDialogMode.Change, "PIN changed"));
        RemovePinCommand = new AsyncRelayCommand(() => RunPinAsync(PinDialogMode.Remove, "PIN lock disabled"));
        SaveBudgetCommand = new RelayCommand(SaveBudget);
        ClearBudgetCommand = new RelayCommand(ClearBudget);
        BackupCommand = new AsyncRelayCommand(BackupAsync);
        RestoreCommand = new AsyncRelayCommand(RestoreAsync);
    }

    public AppTheme Theme
    {
        get => _theme.Current;
        set
        {
            if (_theme.Current == value) return;

            _theme.Apply(value);
            OnPropertyChanged();
        }
    }

    public bool HasPin => _security.HasPin;

    public string PinStatusText => HasPin
        ? "PIN lock is on. The app asks for your PIN every time it opens."
        : "PIN lock is off. Anyone who opens the app can see your data.";

    public string DatabasePath => _database.FilePath;

    public string MonthlyBudgetText
    {
        get => _monthlyBudgetText;
        set => Set(ref _monthlyBudgetText, value);
    }

    public bool HasBudget => _settings.Current.MonthlyBudget > 0;

    public ICommand SetPinCommand { get; }
    public ICommand ChangePinCommand { get; }
    public ICommand RemovePinCommand { get; }
    public ICommand SaveBudgetCommand { get; }
    public ICommand ClearBudgetCommand { get; }
    public ICommand BackupCommand { get; }
    public ICommand RestoreCommand { get; }

    public override void Refresh()
    {
        MonthlyBudgetText = _settings.Current.MonthlyBudget > 0
            ? Formatters.Number(_settings.Current.MonthlyBudget)
            : "";

        OnPropertyChanged(nameof(Theme));
        OnPropertyChanged(nameof(HasPin));
        OnPropertyChanged(nameof(PinStatusText));
        OnPropertyChanged(nameof(HasBudget));
    }

    private void SaveBudget()
    {
        long budget = Formatters.ParseDigits(MonthlyBudgetText);
        _settings.Current.MonthlyBudget = budget;
        _settings.Save();

        MonthlyBudgetText = budget > 0 ? Formatters.Number(budget) : "";
        OnPropertyChanged(nameof(HasBudget));

        _toast.Show(budget > 0
            ? $"Monthly budget set to {Formatters.Rupiah(budget)}"
            : "Monthly budget disabled");
    }

    private void ClearBudget()
    {
        _settings.Current.MonthlyBudget = 0;
        _settings.Save();

        MonthlyBudgetText = "";
        OnPropertyChanged(nameof(HasBudget));
        _toast.Show("Monthly budget cleared");
    }

    private async Task RunPinAsync(PinDialogMode mode, string successMessage)
    {
        if (await _dialogs.ShowAsync(new PinDialogViewModel(_security, mode)))
            _toast.Show(successMessage);
    }

    private bool IsLiveDatabase(string path) =>
        string.Equals(Path.GetFullPath(path), Path.GetFullPath(_database.FilePath), StringComparison.OrdinalIgnoreCase);

    private async Task BackupAsync()
    {
        string? path = _files.PickSavePath(
            "SQLite database|*.db",
            $"TabunganCeritanya_Backup_{DateTime.Now:yyyyMMdd_HHmmss}.db");

        if (path is null) return;

        if (IsLiveDatabase(path))
        {
            await _dialogs.AlertAsync("Backup failed", "Choose a different file than the live database.");
            return;
        }

        try
        {
            _backup.Backup(path);
            _toast.Show("Backup saved");
        }
        catch (Exception ex) when (ex is SqliteException or IOException or UnauthorizedAccessException)
        {
            await _dialogs.AlertAsync("Backup failed", ex.Message);
        }
    }

    private async Task RestoreAsync()
    {
        string? path = _files.PickOpenPath("SQLite database|*.db|All files|*.*");
        if (path is null) return;

        if (IsLiveDatabase(path))
        {
            await _dialogs.AlertAsync("Restore failed", "That is the live database. Choose a backup file instead.");
            return;
        }

        if (!_backup.IsValidBackup(path))
        {
            await _dialogs.AlertAsync("Invalid backup", "The selected file is not a valid Tabungan Ceritanya database.");
            return;
        }

        bool confirmed = await _dialogs.ConfirmAsync(
            "Restore from backup?",
            "All current transactions will be replaced by the contents of this backup. " +
            "A safety copy of your current data is saved next to the database first.",
            "Restore",
            isDanger: true);

        if (!confirmed) return;

        try
        {
            _backup.Restore(path);
            _dataRestored();
            _toast.Show("Data restored");
        }
        catch (Exception ex) when (ex is SqliteException or IOException or UnauthorizedAccessException)
        {
            await _dialogs.AlertAsync("Restore failed", ex.Message);
        }
    }
}
