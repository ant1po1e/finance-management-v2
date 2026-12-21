using System.IO;
using System.Windows.Input;
using TabunganCeritanya.Data;
using TabunganCeritanya.Services;

namespace TabunganCeritanya.ViewModels;

public sealed class MainViewModel : ViewModelBase
{
    private readonly SubscriptionRepository _subscriptionRepo;
    private readonly SubscriptionService _subscriptionService;

    private AppPage _selectedPage;
    private PageViewModel _currentPage;
    private int _dueSubscriptionCount;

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
        _subscriptionRepo = new SubscriptionRepository(database);
        _subscriptionService = new SubscriptionService(_subscriptionRepo, repository);
        var files = new FileDialogService();
        var exporter = new ExcelExportService();
        var privacy = new PrivacyService(settings);

        Dashboard = new DashboardViewModel(repository, _subscriptionRepo, _subscriptionService, settings,
            Toast, privacy, page => SelectedPage = page, OnDataChanged);
        Logs = new LogsViewModel(repository, _subscriptionRepo, Dialogs, Toast, files, exporter, privacy, OnDataChanged);
        Subscriptions = new SubscriptionsViewModel(_subscriptionRepo, repository, _subscriptionService,
            Dialogs, Toast, files, exporter, privacy, OnDataChanged);
        Graph = new GraphViewModel(repository, privacy);
        Settings = new SettingsViewModel(Theme, Security, settings, new BackupService(database), files,
            Dialogs, Toast, database, OnDataRestored);

        Lock = new LockViewModel(Security);
        LockCommand = new RelayCommand(Lock.Lock);

        ProcessDueSubscriptions(showToast: true);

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
    public SubscriptionsViewModel Subscriptions { get; }
    public GraphViewModel Graph { get; }
    public SettingsViewModel Settings { get; }

    public ICommand LockCommand { get; }

    public int DueSubscriptionCount
    {
        get => _dueSubscriptionCount;
        private set
        {
            if (Set(ref _dueSubscriptionCount, value))
                OnPropertyChanged(nameof(HasDueSubscriptions));
        }
    }

    public bool HasDueSubscriptions => _dueSubscriptionCount > 0;

    public AppPage SelectedPage
    {
        get => _selectedPage;
        set
        {
            if (!Set(ref _selectedPage, value)) return;

            if (value is AppPage.Dashboard or AppPage.Subscriptions)
                ProcessDueSubscriptions(showToast: true);

            CurrentPage = value switch
            {
                AppPage.Logs => Logs,
                AppPage.Subscriptions => Subscriptions,
                AppPage.Graph => Graph,
                AppPage.Settings => Settings,
                _ => Dashboard
            };

            CurrentPage.Refresh();
            RefreshDueBadge();
        }
    }

    public PageViewModel CurrentPage
    {
        get => _currentPage;
        private set => Set(ref _currentPage, value);
    }

    private void OnDataChanged()
    {
        RefreshDueBadge();
        CurrentPage.Refresh();
    }

    private void OnDataRestored()
    {
        ProcessDueSubscriptions(showToast: false);
        OnDataChanged();
    }

    private void ProcessDueSubscriptions(bool showToast)
    {
        int recorded = _subscriptionService.ProcessDueSubscriptions();
        RefreshDueBadge();

        if (showToast && recorded > 0)
        {
            Toast.Show(recorded == 1
                ? "1 due subscription recorded automatically"
                : $"{recorded} due subscriptions recorded automatically");
        }
    }

    private void RefreshDueBadge()
    {
        DueSubscriptionCount = _subscriptionRepo.GetDueManualCount(DateTime.Today);
    }
}
