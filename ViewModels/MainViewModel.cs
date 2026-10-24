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

        var repository = new TransactionRepository(database);

        Dialogs = new DialogService();
        Toast = new ToastService();

        Dashboard = new DashboardViewModel(repository, Toast, page => SelectedPage = page);
        Logs = new LogsViewModel(repository, Dialogs, Toast, new FileDialogService(), new ExcelExportService());
        Graph = new GraphViewModel(repository);

        _selectedPage = AppPage.Dashboard;
        _currentPage = Dashboard;
        _currentPage.Refresh();
    }

    public DialogService Dialogs { get; }
    public ToastService Toast { get; }

    public DashboardViewModel Dashboard { get; }
    public LogsViewModel Logs { get; }
    public GraphViewModel Graph { get; }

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
}
