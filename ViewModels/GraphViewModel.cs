using System.Windows.Input;
using TabunganCeritanya.Data;
using TabunganCeritanya.Helpers;

namespace TabunganCeritanya.ViewModels;

public sealed class GraphViewModel : PageViewModel
{
    private readonly TransactionRepository _repository;

    private int _year = DateTime.Now.Year;
    private double[] _income = new double[12];
    private double[] _expense = new double[12];
    private string _totalIncomeText = "Rp 0";
    private string _totalExpenseText = "Rp 0";
    private string _netText = "Rp 0";
    private bool _isNetNegative;

    public GraphViewModel(TransactionRepository repository)
    {
        _repository = repository;

        PreviousYearCommand = new RelayCommand(() => Year--, () => Year > 2000);
        NextYearCommand = new RelayCommand(() => Year++, () => Year < DateTime.Now.Year);
    }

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

    public string TotalIncomeText { get => _totalIncomeText; private set => Set(ref _totalIncomeText, value); }
    public string TotalExpenseText { get => _totalExpenseText; private set => Set(ref _totalExpenseText, value); }
    public string NetText { get => _netText; private set => Set(ref _netText, value); }
    public bool IsNetNegative { get => _isNetNegative; private set => Set(ref _isNetNegative, value); }

    public ICommand PreviousYearCommand { get; }
    public ICommand NextYearCommand { get; }

    public override void Refresh()
    {
        var totals = _repository.GetMonthlyTotals(Year);

        Income = totals.Income.Select(v => (double)v).ToArray();
        Expense = totals.Expense.Select(v => (double)v).ToArray();

        long income = totals.Income.Sum();
        long expense = totals.Expense.Sum();

        TotalIncomeText = Formatters.Rupiah(income);
        TotalExpenseText = Formatters.Rupiah(expense);
        NetText = Formatters.Rupiah(income - expense);
        IsNetNegative = income - expense < 0;
    }
}
