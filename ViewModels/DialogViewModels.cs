using System.Windows.Input;
using TabunganCeritanya.Helpers;
using TabunganCeritanya.Models;

namespace TabunganCeritanya.ViewModels;

public abstract class DialogViewModel : ViewModelBase
{
    private readonly TaskCompletionSource<bool> _completion =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    protected DialogViewModel()
    {
        ConfirmCommand = new RelayCommand(OnConfirm);
        CancelCommand = new RelayCommand(() => Close(false));
    }

    public string Title { get; protected set; } = "";

    public Task<bool> Result => _completion.Task;

    public ICommand ConfirmCommand { get; }
    public ICommand CancelCommand { get; }

    protected virtual void OnConfirm() => Close(true);

    protected void Close(bool confirmed) => _completion.TrySetResult(confirmed);
}

public sealed class MessageDialogViewModel : DialogViewModel
{
    public MessageDialogViewModel(string title, string message, string confirmText, string cancelText,
        bool isDanger, bool showCancel)
    {
        Title = title;
        Message = message;
        ConfirmText = confirmText;
        CancelText = cancelText;
        IsDanger = isDanger;
        ShowCancel = showCancel;
    }

    public string Message { get; }
    public string ConfirmText { get; }
    public string CancelText { get; }
    public bool IsDanger { get; }
    public bool ShowCancel { get; }
}

public sealed class TransactionEditorViewModel : DialogViewModel
{
    private readonly Transaction _original;
    private readonly TimeSpan _timeOfDay;

    private bool _isExpense;
    private string _amountText;
    private string _reason;
    private string _category;
    private DateTime? _date;
    private string? _error;

    public TransactionEditorViewModel(Transaction original)
    {
        Title = "Edit transaction";

        _original = original;
        _timeOfDay = original.Date.TimeOfDay;
        _isExpense = original.Type == TransactionType.Expense;
        _amountText = Formatters.Number(original.Amount);
        _reason = original.Reason ?? "";
        _category = string.IsNullOrWhiteSpace(original.Category) ? "Other" : original.Category!;
        _date = original.Date.Date;
    }

    public string[] Categories => TransactionCategories.All;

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

    public string Category
    {
        get => _category;
        set
        {
            if (Set(ref _category, value)) Error = null;
        }
    }

    public DateTime? Date
    {
        get => _date;
        set
        {
            if (Set(ref _date, value)) Error = null;
        }
    }

    public string? Error
    {
        get => _error;
        private set => Set(ref _error, value);
    }

    protected override void OnConfirm()
    {
        if (Formatters.ParseDigits(AmountText) <= 0)
        {
            Error = "Amount must be greater than 0.";
            return;
        }

        if (IsExpense && string.IsNullOrWhiteSpace(Reason))
        {
            Error = "An expense must have a reason.";
            return;
        }

        if (Date is null)
        {
            Error = "Please select a date.";
            return;
        }

        Close(true);
    }

    public Transaction ToTransaction() => new()
    {
        Id = _original.Id,
        Type = IsExpense ? TransactionType.Expense : TransactionType.Income,
        Amount = Formatters.ParseDigits(AmountText),
        Reason = string.IsNullOrWhiteSpace(Reason) ? null : Reason.Trim(),
        Category = string.IsNullOrWhiteSpace(Category) ? null : Category.Trim(),
        SubscriptionId = _original.SubscriptionId,
        Date = Date!.Value.Date + _timeOfDay
    };
}
