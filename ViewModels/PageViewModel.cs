namespace TabunganCeritanya.ViewModels;

public enum AppPage
{
    Dashboard,
    Logs,
    Graph,
    Settings
}

public abstract class PageViewModel : ViewModelBase
{
    public abstract void Refresh();
}
