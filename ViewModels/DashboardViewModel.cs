using System.Windows.Input;
using TabunganCeritanya.Data;
using TabunganCeritanya.Helpers;
using TabunganCeritanya.Models;
using TabunganCeritanya.Services;

namespace TabunganCeritanya.ViewModels;

public sealed class DashboardViewModel : PageViewModel
{
    private readonly TransactionRepository _repository;
    private readonly SubscriptionRepository _subscriptions;
    private readonly SubscriptionService _subscriptionService;
    private readonly SettingsService _settings;
    private readonly ToastService _toast;
    private readonly PrivacyService _privacy;
    private readonly Action _dataChanged;

    private const string Mask = "Rp ••••••";

    private long _balance;
    private long _income;
    private long _expense;
    private long _monthExpense;
    private long _monthlyBudget;
    private long _monthlySubEstimate;

    private string _amountText = "";
    private string _reason = "";
    private string _selectedCategory = "Food";
    private string? _error;
    private IReadOnlyList<TransactionItem> _recent = Array.Empty<TransactionItem>();
    private IReadOnlyList<SubscriptionItem> _upcoming = Array.Empty<SubscriptionItem>();

    public DashboardViewModel(TransactionRepository repository, SubscriptionRepository subscriptions,
        SubscriptionService subscriptionService, SettingsService settings, ToastService toast,
        PrivacyService privacy, Action<AppPage> navigate, Action dataChanged)
    {
        _repository = repository;
        _subscriptions = subscriptions;
        _subscriptionService = subscriptionService;
        _settings = settings;
        _toast = toast;
        _privacy = privacy;
        _dataChanged = dataChanged;

        _privacy.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(PrivacyService.IsHidden))
                NotifyAmounts();
        };

        AddIncomeCommand = new RelayCommand(() => Add(TransactionType.Income));
        AddExpenseCommand = new RelayCommand(() => Add(TransactionType.Expense));
        ShowAllCommand = new RelayCommand(() => navigate(AppPage.Logs));
        ShowSubscriptionsCommand = new RelayCommand(() => navigate(AppPage.Subscriptions));
        RecordSubscriptionCommand = new RelayCommand(RecordSubscription);
    }

    public string TodayText => Formatters.LongDate(DateTime.Now);

    public string BalanceText => Display(_balance);
    public string IncomeText => Display(_income);
    public string ExpenseText => Display(_expense);

    public bool HasBudget => _monthlyBudget > 0;
    public double BudgetPercent => _monthlyBudget <= 0 ? 0 : Math.Min(100.0, (double)_monthExpense / _monthlyBudget * 100.0);
    public bool IsBudgetWarning => _monthlyBudget > 0 && _monthExpense < _monthlyBudget && (double)_monthExpense / _monthlyBudget >= 0.8;
    public bool IsBudgetOver => _monthlyBudget > 0 && _monthExpense >= _monthlyBudget;

    public string BudgetAmountText => _privacy.IsHidden
        ? $"{Mask} / {Mask}"
        : $"{Formatters.Rupiah(_monthExpense)} / {Formatters.Rupiah(_monthlyBudget)}";

    public string BudgetPercentText => _monthlyBudget <= 0
        ? ""
        : $"{Math.Round((double)_monthExpense / _monthlyBudget * 100)}%";

    public string BudgetSubText
    {
        get
        {
            if (_monthlyBudget <= 0) return "";

            string remaining = _monthExpense > _monthlyBudget
                ? $"Over by {Display(_monthExpense - _monthlyBudget)}"
                : $"{Display(_monthlyBudget - _monthExpense)} left";

            return _monthlySubEstimate > 0
                ? $"{remaining} · Est. subs {Display(_monthlySubEstimate)}/mo"
                : remaining;
        }
    }

    public PrivacyService Privacy => _privacy;

    public string[] Categories => TransactionCategories.All;

    public string SelectedCategory
    {
        get => _selectedCategory;
        set => Set(ref _selectedCategory, value);
    }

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

    public IReadOnlyList<SubscriptionItem> Upcoming
    {
        get => _upcoming;
        private set
        {
            if (Set(ref _upcoming, value))
                OnPropertyChanged(nameof(HasUpcoming));
        }
    }

    public bool HasUpcoming => _upcoming.Count > 0;

    public ICommand AddIncomeCommand { get; }
    public ICommand AddExpenseCommand { get; }
    public ICommand ShowAllCommand { get; }
    public ICommand ShowSubscriptionsCommand { get; }
    public ICommand RecordSubscriptionCommand { get; }

    public override void Refresh()
    {
        var summary = _repository.GetSummary();

        _balance = summary.Balance;
        _income = summary.Income;
        _expense = summary.Expense;

        var now = DateTime.Now;
        _monthExpense = _repository.GetMonthExpense(now.Year, now.Month);
        _monthlyBudget = _settings.Current.MonthlyBudget;

        var activeSubs = _subscriptions.GetActive();
        _monthlySubEstimate = (long)Math.Round(activeSubs
            .Where(s => s.Type == TransactionType.Expense)
            .Sum(s => s.MonthlyEquivalent()));

        NotifyAmounts();

        Upcoming = _subscriptions.GetUpcoming(DateTime.Today.AddDays(14), 3)
            .Select(s => new SubscriptionItem(s))
            .ToList();

        Recent = _repository.GetRecent(HasUpcoming ? 4 : 6)
            .Select(t => new TransactionItem(t))
            .ToList();

        OnPropertyChanged(nameof(TodayText));
    }

    private string Display(long value) => _privacy.IsHidden ? Mask : Formatters.Rupiah(value);

    private void NotifyAmounts()
    {
        OnPropertyChanged(nameof(BalanceText));
        OnPropertyChanged(nameof(IncomeText));
        OnPropertyChanged(nameof(ExpenseText));
        OnPropertyChanged(nameof(HasBudget));
        OnPropertyChanged(nameof(BudgetPercent));
        OnPropertyChanged(nameof(IsBudgetWarning));
        OnPropertyChanged(nameof(IsBudgetOver));
        OnPropertyChanged(nameof(BudgetAmountText));
        OnPropertyChanged(nameof(BudgetPercentText));
        OnPropertyChanged(nameof(BudgetSubText));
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
            Category = string.IsNullOrWhiteSpace(SelectedCategory) ? null : SelectedCategory,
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

    private void RecordSubscription(object? parameter)
    {
        if (parameter is not SubscriptionItem item) return;

        var nextDate = _subscriptionService.RecordNow(item.Model);
        _dataChanged();
        _toast.Show($"Recorded {item.Name} · Next: {Formatters.Date(nextDate)}");
    }
}
