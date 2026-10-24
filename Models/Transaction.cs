namespace TabunganCeritanya.Models;

public enum TransactionType
{
    Income,
    Expense
}

public sealed class Transaction
{
    public long Id { get; init; }
    public TransactionType Type { get; init; }
    public long Amount { get; init; }
    public string? Reason { get; init; }
    public DateTime Date { get; init; }

    public long SignedAmount => Type == TransactionType.Expense ? -Amount : Amount;
}

public readonly record struct FinanceSummary(long Income, long Expense)
{
    public long Balance => Income - Expense;
}

public sealed record MonthlyTotals(long[] Income, long[] Expense);
