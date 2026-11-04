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
    private readonly PrivacyService _privacy;

    private const string Mask = "Rp ••••••";

    private long _balance;
    private long _income;
    private long _expense;
    private string _amountText = "";
    private string _reason = "";
    private string? _error;
    private IReadOnlyList<TransactionItem> _recent = Array.Empty<TransactionItem>();

    public DashboardViewModel(TransactionRepository repository, ToastService toast, PrivacyService privacy,
        Action<AppPage> navigate)
    {
        _repository = repository;
        _toast = toast;
        _privacy = privacy;
        _privacy.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(PrivacyService.IsHidden))
                NotifyAmounts();
        };

        AddIncomeCommand = new RelayCommand(() => Add(TransactionType.Income));
        AddExpenseCommand = new RelayCommand(() => Add(TransactionType.Expense));
        ShowAllCommand = new RelayCommand(() => navigate(AppPage.Logs));
    }

    public string TodayText => Formatters.LongDate(DateTime.Now);

    public string BalanceText => Display(_balance);
    public string IncomeText => Display(_income);
    public string ExpenseText => Display(_expense);

    public PrivacyService Privacy => _privacy;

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

        _balance = summary.Balance;
        _income = summary.Income;
        _expense = summary.Expense;
        NotifyAmounts();

        Recent = _repository.GetRecent(6).Select(t => new TransactionItem(t)).ToList();
        OnPropertyChanged(nameof(TodayText));
    }

    private string Display(long value) => _privacy.IsHidden ? Mask : Formatters.Rupiah(value);

    private void NotifyAmounts()
    {
        OnPropertyChanged(nameof(BalanceText));
        OnPropertyChanged(nameof(IncomeText));
        OnPropertyChanged(nameof(ExpenseText));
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
