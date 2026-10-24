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
    Third
}

public sealed class LogsViewModel : PageViewModel
{
    private readonly TransactionRepository _repository;
    private readonly DialogService _dialogs;
    private readonly ToastService _toast;
    private readonly FileDialogService _files;
    private readonly ExcelExportService _exporter;

    private IReadOnlyList<Transaction> _all = Array.Empty<Transaction>();
    private IReadOnlyList<Transaction> _filtered = Array.Empty<Transaction>();
    private IReadOnlyList<TransactionItem> _items = Array.Empty<TransactionItem>();

    private string _searchText = "";
    private TermFilter _selectedTerm;
    private string _countText = "";
    private string _incomeText = "";
    private string _expenseText = "";

    public LogsViewModel(TransactionRepository repository, DialogService dialogs, ToastService toast,
        FileDialogService files, ExcelExportService exporter)
    {
        _repository = repository;
        _dialogs = dialogs;
        _toast = toast;
        _files = files;
        _exporter = exporter;

        _selectedTerm = DateTime.Now.Month switch
        {
            <= 4 => TermFilter.First,
            <= 8 => TermFilter.Second,
            _ => TermFilter.Third
        };

        EditCommand = new AsyncRelayCommand(EditAsync);
        DeleteCommand = new AsyncRelayCommand(DeleteAsync);
        ExportCommand = new AsyncRelayCommand(ExportAsync);
    }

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
            if (Set(ref _selectedTerm, value)) ApplyFilter();
        }
    }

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
        : "Try changing your search or choose a different period.";

    public string CountText { get => _countText; private set => Set(ref _countText, value); }
    public string IncomeText { get => _incomeText; private set => Set(ref _incomeText, value); }
    public string ExpenseText { get => _expenseText; private set => Set(ref _expenseText, value); }

    public string PeriodText => SelectedTerm switch
    {
        TermFilter.First => $"January – April {DateTime.Now.Year}",
        TermFilter.Second => $"May – August {DateTime.Now.Year}",
        TermFilter.Third => $"September – December {DateTime.Now.Year}",
        _ => "All time"
    };

    public ICommand EditCommand { get; }
    public ICommand DeleteCommand { get; }
    public ICommand ExportCommand { get; }

    public override void Refresh()
    {
        _all = _repository.GetAll();
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        IEnumerable<Transaction> query = _all;

        if (SelectedTerm != TermFilter.All)
        {
            int year = DateTime.Now.Year;
            var (first, last) = SelectedTerm switch
            {
                TermFilter.First => (1, 4),
                TermFilter.Second => (5, 8),
                _ => (9, 12)
            };

            query = query.Where(t => t.Date.Year == year && t.Date.Month >= first && t.Date.Month <= last);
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

        if (keyword.Length >= 3)
        {
            string typeLabel = t.Type == TransactionType.Expense
                ? "Expense"
                : "Income";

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

    private async Task DeleteAsync(object? parameter)
    {
        if (parameter is not TransactionItem item) return;

        bool confirmed = await _dialogs.ConfirmAsync(
            "Delete transaction?",
            $"\"{item.Title}\" ({item.AmountText}) will be permanently deleted.",
            "Delete",
            isDanger: true);

        if (!confirmed) return;

        _repository.Delete(item.Model.Id);
        Refresh();
        _toast.Show("Transaction deleted");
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
            _exporter.Export(_filtered, path);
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
