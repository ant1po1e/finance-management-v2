using TabunganCeritanya.Helpers;
using TabunganCeritanya.Models;

namespace TabunganCeritanya.ViewModels;

public sealed class SubscriptionEditorViewModel : DialogViewModel
{
    private readonly Subscription? _original;

    private bool _isExpense;
    private string _name;
    private string _amountText;
    private BillingCycle _cycle;
    private string _intervalText;
    private DateTime? _nextBillingDate;
    private bool _autoRecord;
    private string _notes;
    private string? _error;

    public SubscriptionEditorViewModel(Subscription? original = null)
    {
        _original = original;
        Title = original is null ? "Add subscription" : "Edit subscription";

        _isExpense = original?.Type != TransactionType.Income;
        _name = original?.Name ?? "";
        _amountText = original is null ? "" : Formatters.Number(original.Amount);
        _cycle = original?.Cycle ?? BillingCycle.Monthly;
        _intervalText = (original?.SafeInterval ?? 1).ToString();
        _nextBillingDate = original?.NextBillingDate.Date ?? DateTime.Today;
        _autoRecord = original?.AutoRecord ?? true;
        _notes = original?.Notes ?? "";
    }

    public bool IsExpense
    {
        get => _isExpense;
        set
        {
            if (!Set(ref _isExpense, value)) return;
            OnPropertyChanged(nameof(IsIncome));
            Error = null;
        }
    }

    public bool IsIncome
    {
        get => !_isExpense;
        set => IsExpense = !value;
    }

    public string Name
    {
        get => _name;
        set
        {
            if (Set(ref _name, value)) Error = null;
        }
    }

    public string AmountText
    {
        get => _amountText;
        set
        {
            if (Set(ref _amountText, value)) Error = null;
        }
    }

    public BillingCycle Cycle
    {
        get => _cycle;
        set
        {
            if (Set(ref _cycle, value)) Error = null;
        }
    }

    public string IntervalText
    {
        get => _intervalText;
        set
        {
            if (Set(ref _intervalText, value)) Error = null;
        }
    }

    public DateTime? NextBillingDate
    {
        get => _nextBillingDate;
        set
        {
            if (Set(ref _nextBillingDate, value)) Error = null;
        }
    }

    public bool AutoRecord
    {
        get => _autoRecord;
        set => Set(ref _autoRecord, value);
    }

    public string Notes
    {
        get => _notes;
        set
        {
            if (Set(ref _notes, value)) Error = null;
        }
    }

    public string? Error
    {
        get => _error;
        private set => Set(ref _error, value);
    }

    protected override void OnConfirm()
    {
        if (string.IsNullOrWhiteSpace(Name))
        {
            Error = "Please enter a subscription name.";
            return;
        }

        if (Formatters.ParseDigits(AmountText) <= 0)
        {
            Error = "Amount must be greater than 0.";
            return;
        }

        if (!int.TryParse(IntervalText.Trim(), out int interval) || interval < 1 || interval > 99)
        {
            Error = "Interval must be a number between 1 and 99.";
            return;
        }

        if (NextBillingDate is null)
        {
            Error = "Please select the next billing date.";
            return;
        }

        Close(true);
    }

    public Subscription ToSubscription()
    {
        var nextDate = NextBillingDate!.Value.Date;
        int interval = int.TryParse(IntervalText.Trim(), out int parsed) && parsed >= 1 ? parsed : 1;

        int billingDay = _original is not null && _original.NextBillingDate.Date == nextDate
            ? _original.BillingDay
            : nextDate.Day;

        return new Subscription
        {
            Id = _original?.Id ?? 0,
            Name = Name.Trim(),
            Amount = Formatters.ParseDigits(AmountText),
            Type = IsExpense ? TransactionType.Expense : TransactionType.Income,
            Cycle = Cycle,
            Interval = interval,
            BillingDay = billingDay,
            NextBillingDate = nextDate,
            IsActive = _original?.IsActive ?? true,
            AutoRecord = AutoRecord,
            Notes = string.IsNullOrWhiteSpace(Notes) ? null : Notes.Trim(),
            CreatedAt = _original?.CreatedAt ?? DateTime.Now
        };
    }
}
