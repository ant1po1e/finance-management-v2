using System.IO;
using System.Windows.Input;
using TabunganCeritanya.Data;
using TabunganCeritanya.Services;

namespace TabunganCeritanya.ViewModels;

public sealed class MainViewModel : ViewModelBase
{
    private AppPage _selectedPage;
    private PageViewModel _currentPage;

    public MainViewModel()
    {
        var database = new Database();
        database.Initialize();

        var settings = new SettingsService(Path.GetDirectoryName(database.FilePath) ?? AppContext.BaseDirectory);

        Theme = new ThemeService(settings);
        Theme.Initialize();

        Security = new SecurityService(settings);
        Dialogs = new DialogService();
        Toast = new ToastService();

        var repository = new TransactionRepository(database);
        var files = new FileDialogService();
        var privacy = new PrivacyService(settings);

        Dashboard = new DashboardViewModel(repository, Toast, privacy, page => SelectedPage = page);
        Logs = new LogsViewModel(repository, Dialogs, Toast, files, new ExcelExportService(), privacy, RefreshCurrentPage);
        Graph = new GraphViewModel(repository, privacy);
        Settings = new SettingsViewModel(Theme, Security, new BackupService(database), files, Dialogs, Toast,
            database, RefreshCurrentPage);

        Lock = new LockViewModel(Security);
        LockCommand = new RelayCommand(Lock.Lock);

        _selectedPage = AppPage.Dashboard;
        _currentPage = Dashboard;
        _currentPage.Refresh();
    }

    public ThemeService Theme { get; }
    public SecurityService Security { get; }
    public DialogService Dialogs { get; }
    public ToastService Toast { get; }
    public LockViewModel Lock { get; }

    public DashboardViewModel Dashboard { get; }
    public LogsViewModel Logs { get; }
    public GraphViewModel Graph { get; }
    public SettingsViewModel Settings { get; }

    public ICommand LockCommand { get; }

    public AppPage SelectedPage
    {
        get => _selectedPage;
        set
        {
            if (!Set(ref _selectedPage, value)) return;

            CurrentPage = value switch
            {
                AppPage.Logs => Logs,
                AppPage.Graph => Graph,
                AppPage.Settings => Settings,
                _ => Dashboard
            };

            CurrentPage.Refresh();
        }
    }

    public PageViewModel CurrentPage
    {
        get => _currentPage;
        private set => Set(ref _currentPage, value);
    }

    private void RefreshCurrentPage() => CurrentPage.Refresh();
}
