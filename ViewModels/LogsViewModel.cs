using System.IO;
using System.Windows.Input;
using TabunganCeritanya.Data;
using TabunganCeritanya.Helpers;
using TabunganCeritanya.Models;
using TabunganCeritanya.Services;

namespace TabunganCeritanya.ViewModels;

public enum TermFilter
{
    All,
    First,
    Second,
    Third,
    Custom
}

public enum TypeFilter
{
    All,
    Income,
    Expense
}

public sealed class LogsViewModel : PageViewModel
{
    private readonly TransactionRepository _repository;
    private readonly SubscriptionRepository _subscriptions;
    private readonly DialogService _dialogs;
    private readonly ToastService _toast;
    private readonly FileDialogService _files;
    private readonly ExcelExportService _exporter;
    private readonly Action _dataChanged;
    private readonly PrivacyService _privacy;

    private IReadOnlyList<Transaction> _all = Array.Empty<Transaction>();
    private IReadOnlyList<Transaction> _filtered = Array.Empty<Transaction>();
    private IReadOnlyList<TransactionItem> _items = Array.Empty<TransactionItem>();

    private string _searchText = "";
    private TermFilter _selectedTerm;
    private TypeFilter _selectedType = TypeFilter.All;
    private string _selectedCategory = TransactionCategories.AllFilter;
    private int _year = DateTime.Now.Year;
    private DateTime? _fromDate;
    private DateTime? _toDate;
    private string _countText = "";
    private string _incomeText = "";
    private string _expenseText = "";

    public LogsViewModel(TransactionRepository repository, SubscriptionRepository subscriptions,
        DialogService dialogs, ToastService toast, FileDialogService files, ExcelExportService exporter,
        PrivacyService privacy, Action dataChanged)
    {
        _repository = repository;
        _subscriptions = subscriptions;
        _dialogs = dialogs;
        _toast = toast;
        _files = files;
        _exporter = exporter;
        _dataChanged = dataChanged;
        _privacy = privacy;

        _selectedTerm = DateTime.Now.Month switch
        {
            <= 4 => TermFilter.First,
            <= 8 => TermFilter.Second,
            _ => TermFilter.Third
        };

        PreviousYearCommand = new RelayCommand(() => Year--, () => Year > 2000);
        NextYearCommand = new RelayCommand(() => Year++, () => Year < DateTime.Now.Year);

        EditCommand = new AsyncRelayCommand(EditAsync);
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

    public TermFilter SelectedTerm
    {
        get => _selectedTerm;
        set
        {
            if (!Set(ref _selectedTerm, value)) return;

            if (value == TermFilter.Custom && _fromDate is null && _toDate is null)
            {
                _fromDate = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
                _toDate = DateTime.Today;
                OnPropertyChanged(nameof(FromDate));
                OnPropertyChanged(nameof(ToDate));
            }

            OnPropertyChanged(nameof(ShowYearPicker));
            OnPropertyChanged(nameof(ShowCustomRange));
            ApplyFilter();
        }
    }

    public TypeFilter SelectedType
    {
        get => _selectedType;
        set
        {
            if (Set(ref _selectedType, value)) ApplyFilter();
        }
    }

    public string[] CategoryOptions => TransactionCategories.FilterOptions;

    public string SelectedCategory
    {
        get => _selectedCategory;
        set
        {
            if (Set(ref _selectedCategory, value)) ApplyFilter();
        }
    }

    public int Year
    {
        get => _year;
        set
        {
            if (Set(ref _year, value)) ApplyFilter();
        }
    }

    public DateTime? FromDate
    {
        get => _fromDate;
        set
        {
            if (Set(ref _fromDate, value)) ApplyFilter();
        }
    }

    public DateTime? ToDate
    {
        get => _toDate;
        set
        {
            if (Set(ref _toDate, value)) ApplyFilter();
        }
    }

    public bool ShowYearPicker => SelectedTerm is TermFilter.First or TermFilter.Second or TermFilter.Third;

    public bool ShowCustomRange => SelectedTerm == TermFilter.Custom;

    public IReadOnlyList<TransactionItem> Items
    {
        get => _items;
        private set
        {
            if (Set(ref _items, value))
                OnPropertyChanged(nameof(IsEmpty));
        }
    }

    public bool IsEmpty => _items.Count == 0;

    public string EmptyTitle => _all.Count == 0 ? "No transactions yet" : "No results";

    public string EmptyHint => _all.Count == 0
        ? "Record your first income or expense on the Overview page."
        : "Try changing your search or filters.";

    public string CountText { get => _countText; private set => Set(ref _countText, value); }
    public string IncomeText { get => _incomeText; private set => Set(ref _incomeText, value); }
    public string ExpenseText { get => _expenseText; private set => Set(ref _expenseText, value); }

    public string PeriodText => SelectedTerm switch
    {
        TermFilter.First => $"January – April {Year}",
        TermFilter.Second => $"May – August {Year}",
        TermFilter.Third => $"September – December {Year}",
        TermFilter.Custom => CustomRangeText(),
        _ => "All time"
    };

    public ICommand PreviousYearCommand { get; }
    public ICommand NextYearCommand { get; }
    public ICommand EditCommand { get; }
    public ICommand DeleteCommand { get; }
    public ICommand ExportCommand { get; }

    public override void Refresh()
    {
        _all = _repository.GetAll();
        ApplyFilter();
    }

    private string CustomRangeText() => (FromDate, ToDate) switch
    {
        ({ } start, { } end) => $"{Formatters.Date(start)} – {Formatters.Date(end)}",
        ({ } start, null) => $"From {Formatters.Date(start)}",
        (null, { } end) => $"Until {Formatters.Date(end)}",
        _ => "Any date"
    };

    private void ApplyFilter()
    {
        IEnumerable<Transaction> query = _all;

        switch (SelectedTerm)
        {
            case TermFilter.First or TermFilter.Second or TermFilter.Third:
                var (first, last) = SelectedTerm switch
                {
                    TermFilter.First => (1, 4),
                    TermFilter.Second => (5, 8),
                    _ => (9, 12)
                };

                query = query.Where(t => t.Date.Year == Year && t.Date.Month >= first && t.Date.Month <= last);
                break;

            case TermFilter.Custom:
                if (FromDate is { } start)
                    query = query.Where(t => t.Date.Date >= start.Date);

                if (ToDate is { } end)
                    query = query.Where(t => t.Date.Date <= end.Date);
                break;
        }

        if (SelectedType != TypeFilter.All)
        {
            var type = SelectedType == TypeFilter.Income ? TransactionType.Income : TransactionType.Expense;
            query = query.Where(t => t.Type == type);
        }

        if (!string.IsNullOrEmpty(SelectedCategory) && SelectedCategory != TransactionCategories.AllFilter)
        {
            query = query.Where(t => string.Equals(t.Category, SelectedCategory, StringComparison.OrdinalIgnoreCase));
        }

        string keyword = SearchText.Trim();
        if (keyword.Length > 0)
            query = query.Where(t => Matches(t, keyword));

        _filtered = query.ToList();
        Items = _filtered.Select(t => new TransactionItem(t)).ToList();

        long income = _filtered.Where(t => t.Type == TransactionType.Income).Sum(t => t.Amount);
        long expense = _filtered.Where(t => t.Type == TransactionType.Expense).Sum(t => t.Amount);

        CountText = _filtered.Count == 1 ? "1 transaction" : $"{_filtered.Count} transactions";
        IncomeText = "+" + Formatters.Rupiah(income);
        ExpenseText = "-" + Formatters.Rupiah(expense);

        OnPropertyChanged(nameof(PeriodText));
        OnPropertyChanged(nameof(EmptyTitle));
        OnPropertyChanged(nameof(EmptyHint));
    }

    private static bool Matches(Transaction t, string keyword)
    {
        const StringComparison cmp = StringComparison.CurrentCultureIgnoreCase;

        if (t.Reason?.Contains(keyword, cmp) == true)
            return true;

        if (t.Category?.Contains(keyword, cmp) == true)
            return true;

        if (keyword.Length >= 3)
        {
            string typeLabel = t.Type == TransactionType.Expense ? "Expense" : "Income";

            if (typeLabel.Contains(keyword, cmp))
                return true;
        }

        if (keyword.Length >= 2 && Formatters.Date(t.Date).Contains(keyword, cmp))
            return true;

        if (keyword.All(c => char.IsDigit(c) || c == '.'))
        {
            string digits = new(keyword.Where(char.IsDigit).ToArray());
            if (digits.Length > 0 && t.Amount.ToString().Contains(digits, StringComparison.Ordinal))
                return true;
        }

        return false;
    }

    private async Task EditAsync(object? parameter)
    {
        if (parameter is not TransactionItem item) return;

        var editor = new TransactionEditorViewModel(item.Model);
        if (!await _dialogs.ShowAsync(editor)) return;

        _repository.Update(editor.ToTransaction());
        Refresh();
        _toast.Show("Transaction updated");
    }

    private void Delete(object? parameter)
    {
        if (parameter is not TransactionItem item) return;

        var model = item.Model;

        _repository.Delete(model.Id);
        Refresh();

        _toast.Show("Transaction deleted", "Undo", () =>
        {
            _repository.Restore(model);
            _dataChanged();
        });
    }

    private async Task ExportAsync()
    {
        if (_filtered.Count == 0)
        {
            _toast.Show("No data to export");
            return;
        }

        string? path = _files.PickSavePath(
            "Excel Workbook|*.xlsx",
            $"FinanceLogs_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");

        if (path is null) return;

        try
        {
            _exporter.Export(_filtered, path, _subscriptions.GetAll(), _repository.GetTotalsBySubscription());
            _toast.Show("Exported to Excel successfully");
        }
        catch (IOException ex)
        {
            await _dialogs.AlertAsync("Export failed", ex.Message);
        }
        catch (UnauthorizedAccessException ex)
        {
            await _dialogs.AlertAsync("Export failed", ex.Message);
        }
    }
}
