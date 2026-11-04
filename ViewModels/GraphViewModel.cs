using System.Windows.Input;
using TabunganCeritanya.Data;
using TabunganCeritanya.Helpers;
using TabunganCeritanya.Services;

namespace TabunganCeritanya.ViewModels;

public sealed class GraphViewModel : PageViewModel
{
    private readonly TransactionRepository _repository;
    private readonly PrivacyService _privacy;

    private int _year = DateTime.Now.Year;
    private double[] _income = new double[12];
    private double[] _expense = new double[12];
    private const string Mask = "Rp ••••••";

    private long _totalIncome;
    private long _totalExpense;
    private bool _isNetNegative;

    public GraphViewModel(TransactionRepository repository, PrivacyService privacy)
    {
        _repository = repository;
        _privacy = privacy;
        _privacy.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(PrivacyService.IsHidden))
                NotifyAmounts();
        };

        PreviousYearCommand = new RelayCommand(() => Year--, () => Year > 2000);
        NextYearCommand = new RelayCommand(() => Year++, () => Year < DateTime.Now.Year);
    }

    public PrivacyService Privacy => _privacy;

    public int Year
    {
        get => _year;
        set
        {
            if (!Set(ref _year, value)) return;
            Refresh();
        }
    }

    public string[] Labels => Formatters.MonthShort;

    public double[] Income { get => _income; private set => Set(ref _income, value); }
    public double[] Expense { get => _expense; private set => Set(ref _expense, value); }

    public string TotalIncomeText => Display(_totalIncome);
    public string TotalExpenseText => Display(_totalExpense);
    public string NetText => Display(_totalIncome - _totalExpense);
    public bool IsNetNegative { get => _isNetNegative; private set => Set(ref _isNetNegative, value); }

    public ICommand PreviousYearCommand { get; }
    public ICommand NextYearCommand { get; }

    public override void Refresh()
    {
        var totals = _repository.GetMonthlyTotals(Year);

        Income = totals.Income.Select(v => (double)v).ToArray();
        Expense = totals.Expense.Select(v => (double)v).ToArray();

        _totalIncome = totals.Income.Sum();
        _totalExpense = totals.Expense.Sum();

        IsNetNegative = _totalIncome - _totalExpense < 0;
        NotifyAmounts();
    }

    private string Display(long value) => _privacy.IsHidden ? Mask : Formatters.Rupiah(value);

    private void NotifyAmounts()
    {
        OnPropertyChanged(nameof(TotalIncomeText));
        OnPropertyChanged(nameof(TotalExpenseText));
        OnPropertyChanged(nameof(NetText));
    }
}
