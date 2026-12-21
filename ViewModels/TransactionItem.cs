using TabunganCeritanya.Helpers;
using TabunganCeritanya.Models;

namespace TabunganCeritanya.ViewModels;

public sealed class TransactionItem
{
    public TransactionItem(Transaction model) => Model = model;

    public Transaction Model { get; }

    public bool IsExpense => Model.Type == TransactionType.Expense;

    public string TypeText => IsExpense ? "Expense" : "Income";

    public string Title => string.IsNullOrWhiteSpace(Model.Reason) ? TypeText : Model.Reason!;

    public string? Category => Model.Category;

    public bool HasCategory => !string.IsNullOrWhiteSpace(Model.Category);

    public string AmountText => (IsExpense ? "-" : "+") + Formatters.Rupiah(Model.Amount);

    public string DateText => Formatters.Date(Model.Date);
}
