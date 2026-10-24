using System.Windows.Input;
using TabunganCeritanya.Data;
using TabunganCeritanya.Helpers;
using TabunganCeritanya.Models;
using TabunganCeritanya.Services;

namespace TabunganCeritanya.ViewModels;

public sealed class DashboardViewModel : PageViewModel
{
    private readonly TransactionRepository _repository;
    private readonly ToastService _toast;

    private string _balanceText = "Rp 0";
    private string _incomeText = "Rp 0";
    private string _expenseText = "Rp 0";
    private string _amountText = "";
    private string _reason = "";
    private string? _error;
    private IReadOnlyList<TransactionItem> _recent = Array.Empty<TransactionItem>();

    public DashboardViewModel(TransactionRepository repository, ToastService toast, Action<AppPage> navigate)
    {
        _repository = repository;
        _toast = toast;

        AddIncomeCommand = new RelayCommand(() => Add(TransactionType.Income));
        AddExpenseCommand = new RelayCommand(() => Add(TransactionType.Expense));
        ShowAllCommand = new RelayCommand(() => navigate(AppPage.Logs));
    }

    public string TodayText => Formatters.LongDate(DateTime.Now);

    public string BalanceText { get => _balanceText; private set => Set(ref _balanceText, value); }
    public string IncomeText { get => _incomeText; private set => Set(ref _incomeText, value); }
    public string ExpenseText { get => _expenseText; private set => Set(ref _expenseText, value); }

    public string AmountText
    {
        get => _amountText;
        set
        {
            if (Set(ref _amountText, value)) Error = null;
        }
    }

    public string Reason
    {
        get => _reason;
        set
        {
            if (Set(ref _reason, value)) Error = null;
        }
    }

    public string? Error { get => _error; private set => Set(ref _error, value); }

    public IReadOnlyList<TransactionItem> Recent
    {
        get => _recent;
        private set
        {
            if (Set(ref _recent, value))
                OnPropertyChanged(nameof(HasRecent));
        }
    }

    public bool HasRecent => _recent.Count > 0;

    public ICommand AddIncomeCommand { get; }
    public ICommand AddExpenseCommand { get; }
    public ICommand ShowAllCommand { get; }

    public override void Refresh()
    {
        var summary = _repository.GetSummary();

        BalanceText = Formatters.Rupiah(summary.Balance);
        IncomeText = Formatters.Rupiah(summary.Income);
        ExpenseText = Formatters.Rupiah(summary.Expense);

        Recent = _repository.GetRecent(6).Select(t => new TransactionItem(t)).ToList();
        OnPropertyChanged(nameof(TodayText));
    }

    private void Add(TransactionType type)
    {
        long amount = Formatters.ParseDigits(AmountText);
        string? reason = string.IsNullOrWhiteSpace(Reason) ? null : Reason.Trim();

        if (amount <= 0)
        {
            Error = "Enter an amount first.";
            return;
        }

        if (type == TransactionType.Expense && reason is null)
        {
            Error = "An expense must have a reason.";
            return;
        }

        _repository.Insert(new Transaction
        {
            Type = type,
            Amount = amount,
            Reason = reason,
            Date = DateTime.Now
        });

        AmountText = "";
        Reason = "";
        Error = null;
        Refresh();

        _toast.Show(type == TransactionType.Income
            ? $"Income of {Formatters.Rupiah(amount)} recorded"
            : $"Expense of {Formatters.Rupiah(amount)} recorded");
    }
}
