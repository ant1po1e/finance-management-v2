using System.IO;
using System.Windows.Input;
using TabunganCeritanya.Data;
using TabunganCeritanya.Helpers;
using TabunganCeritanya.Models;
using TabunganCeritanya.Services;

namespace TabunganCeritanya.ViewModels;

public enum SubscriptionFilter
{
    All,
    Active,
    Paused
}

public sealed class SubscriptionsViewModel : PageViewModel
{
    private readonly SubscriptionRepository _repository;
    private readonly TransactionRepository _transactions;
    private readonly SubscriptionService _service;
    private readonly DialogService _dialogs;
    private readonly ToastService _toast;
    private readonly FileDialogService _files;
    private readonly ExcelExportService _exporter;
    private readonly PrivacyService _privacy;
    private readonly Action _dataChanged;

    private IReadOnlyList<Subscription> _all = Array.Empty<Subscription>();
    private IReadOnlyList<Subscription> _filtered = Array.Empty<Subscription>();
    private Dictionary<long, (long Total, int Count)> _paymentTotals = new();
    private IReadOnlyList<SubscriptionItem> _items = Array.Empty<SubscriptionItem>();

    private string _searchText = "";
    private SubscriptionFilter _selectedFilter = SubscriptionFilter.All;

    private string _monthlyExpenseText = "Rp 0";
    private string _yearlyExpenseText = "Rp 0";
    private string _activeCountText = "0 active";
    private string _nextDueSummary = "No upcoming renewals";
    private string _listCountText = "0 subscriptions";

    public SubscriptionsViewModel(SubscriptionRepository repository, TransactionRepository transactions,
        SubscriptionService service, DialogService dialogs, ToastService toast,
        FileDialogService files, ExcelExportService exporter, PrivacyService privacy, Action dataChanged)
    {
        _repository = repository;
        _transactions = transactions;
        _service = service;
        _dialogs = dialogs;
        _toast = toast;
        _files = files;
        _exporter = exporter;
        _privacy = privacy;
        _dataChanged = dataChanged;

        AddCommand = new AsyncRelayCommand(AddAsync);
        EditCommand = new AsyncRelayCommand(EditAsync);
        RecordNowCommand = new RelayCommand(RecordNow);
        ToggleActiveCommand = new RelayCommand(ToggleActive);
        DeleteCommand = new RelayCommand(Delete);
        ExportCommand = new AsyncRelayCommand(ExportAsync);
    }

    public PrivacyService Privacy => _privacy;

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (Set(ref _searchText, value)) ApplyFilter();
        }
    }

    public SubscriptionFilter SelectedFilter
    {
        get => _selectedFilter;
        set
        {
            if (Set(ref _selectedFilter, value)) ApplyFilter();
        }
    }

    public IReadOnlyList<SubscriptionItem> Items
    {
        get => _items;
        private set
        {
            if (Set(ref _items, value))
                OnPropertyChanged(nameof(IsEmpty));
        }
    }

    public bool IsEmpty => _items.Count == 0;

    public string EmptyTitle => _all.Count == 0 ? "No subscriptions yet" : "No matching subscriptions";

    public string EmptyHint => _all.Count == 0
        ? "Add your weekly, monthly, or yearly subscriptions to track recurring costs and auto-record them."
        : "Try changing your search or status filter.";

    public string MonthlyExpenseText { get => _monthlyExpenseText; private set => Set(ref _monthlyExpenseText, value); }
    public string YearlyExpenseText { get => _yearlyExpenseText; private set => Set(ref _yearlyExpenseText, value); }
    public string ActiveCountText { get => _activeCountText; private set => Set(ref _activeCountText, value); }
    public string NextDueSummary { get => _nextDueSummary; private set => Set(ref _nextDueSummary, value); }
    public string ListCountText { get => _listCountText; private set => Set(ref _listCountText, value); }

    public ICommand AddCommand { get; }
    public ICommand EditCommand { get; }
    public ICommand RecordNowCommand { get; }
    public ICommand ToggleActiveCommand { get; }
    public ICommand DeleteCommand { get; }
    public ICommand ExportCommand { get; }

    public override void Refresh()
    {
        _all = _repository.GetAll();
        _paymentTotals = _transactions.GetTotalsBySubscription();
        UpdateSummary();
        ApplyFilter();
    }

    private void UpdateSummary()
    {
        var active = _all.Where(s => s.IsActive).ToList();
        var activeExpenses = active.Where(s => s.Type == TransactionType.Expense).ToList();

        long monthlyExpense = (long)Math.Round(activeExpenses.Sum(s => s.MonthlyEquivalent()));
        long yearlyExpense = (long)Math.Round(activeExpenses.Sum(s => s.YearlyEquivalent()));

        MonthlyExpenseText = Formatters.Rupiah(monthlyExpense);
        YearlyExpenseText = Formatters.Rupiah(yearlyExpense);
        ActiveCountText = active.Count == 1 ? "1 active" : $"{active.Count} active";

        var next = active.OrderBy(s => s.NextBillingDate).FirstOrDefault();
        NextDueSummary = next is null
            ? "No upcoming renewals"
            : $"{next.Name} · {Formatters.Date(next.NextBillingDate)}";
    }

    private void ApplyFilter()
    {
        IEnumerable<Subscription> query = _all;

        query = SelectedFilter switch
        {
            SubscriptionFilter.Active => query.Where(s => s.IsActive),
            SubscriptionFilter.Paused => query.Where(s => !s.IsActive),
            _ => query
        };

        string keyword = SearchText.Trim();
        if (keyword.Length > 0)
        {
            const StringComparison cmp = StringComparison.CurrentCultureIgnoreCase;
            query = query.Where(s =>
                s.Name.Contains(keyword, cmp) ||
                s.Notes?.Contains(keyword, cmp) == true ||
                Subscription.CycleLabel(s.Cycle, s.Interval).Contains(keyword, cmp));
        }

        _filtered = query.ToList();
        Items = _filtered.Select(s =>
        {
            var stats = _paymentTotals.TryGetValue(s.Id, out var pair) ? pair : (Total: 0L, Count: 0);
            return new SubscriptionItem(s, stats.Total, stats.Count);
        }).ToList();

        ListCountText = _filtered.Count == 1 ? "1 subscription" : $"{_filtered.Count} subscriptions";

        OnPropertyChanged(nameof(EmptyTitle));
        OnPropertyChanged(nameof(EmptyHint));
    }

    private async Task AddAsync()
    {
        var editor = new SubscriptionEditorViewModel();
        if (!await _dialogs.ShowAsync(editor)) return;

        var model = editor.ToSubscription();
        _repository.Insert(model);

        int autoRecorded = _service.ProcessDueSubscriptions();
        _dataChanged();

        if (autoRecorded > 0)
            _toast.Show($"Subscription added & {autoRecorded} due transaction recorded");
        else
            _toast.Show($"Subscription \"{model.Name}\" added");
    }

    private async Task EditAsync(object? parameter)
    {
        if (parameter is not SubscriptionItem item) return;

        var editor = new SubscriptionEditorViewModel(item.Model);
        if (!await _dialogs.ShowAsync(editor)) return;

        _repository.Update(editor.ToSubscription());
        _service.ProcessDueSubscriptions();
        _dataChanged();
        _toast.Show("Subscription updated");
    }

    private void RecordNow(object? parameter)
    {
        if (parameter is not SubscriptionItem item) return;

        var nextDate = _service.RecordNow(item.Model);
        _dataChanged();
        _toast.Show($"Recorded {item.Name} · Next: {Formatters.Date(nextDate)}");
    }

    private void ToggleActive(object? parameter)
    {
        if (parameter is not SubscriptionItem item) return;

        bool nextActive = !item.Model.IsActive;
        _repository.SetActive(item.Model.Id, nextActive);
        _dataChanged();

        _toast.Show(nextActive
            ? $"Resumed \"{item.Name}\""
            : $"Paused \"{item.Name}\"");
    }

    private void Delete(object? parameter)
    {
        if (parameter is not SubscriptionItem item) return;

        var model = item.Model;
        _repository.Delete(model.Id);
        _dataChanged();

        _toast.Show($"Deleted \"{model.Name}\"", "Undo", () =>
        {
            _repository.Restore(model);
            _dataChanged();
        });
    }

    private async Task ExportAsync()
    {
        if (_filtered.Count == 0)
        {
            _toast.Show("No subscriptions to export");
            return;
        }

        string? path = _files.PickSavePath(
            "Excel Workbook|*.xlsx",
            $"Subscriptions_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");

        if (path is null) return;

        try
        {
            _exporter.ExportSubscriptions(_filtered, _paymentTotals, path);
            _toast.Show("Exported subscriptions to Excel");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            await _dialogs.AlertAsync("Export failed", ex.Message);
        }
    }
}
