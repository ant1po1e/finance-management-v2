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
    public string? Category { get; init; }
    public long? SubscriptionId { get; init; }
    public DateTime Date { get; init; }

    public long SignedAmount => Type == TransactionType.Expense ? -Amount : Amount;
}

public readonly record struct FinanceSummary(long Income, long Expense)
{
    public long Balance => Income - Expense;
}

public sealed record MonthlyTotals(long[] Income, long[] Expense);

public sealed record CategoryTotal(string Category, long Amount);

public static class TransactionCategories
{
    public const string AllFilter = "All categories";
    public const string Uncategorized = "Uncategorized";

    public static readonly string[] Expense =
    {
        "Food", "Transport", "Bills", "Subscription", "Shopping", "Entertainment", "Health", "Other"
    };

    public static readonly string[] Income =
    {
        "Salary", "Freelance", "Bonus", "Investment", "Gift", "Other"
    };

    public static readonly string[] All =
    {
        "Food", "Transport", "Bills", "Subscription", "Shopping", "Entertainment", "Health",
        "Salary", "Freelance", "Bonus", "Investment", "Gift", "Other"
    };

    public static readonly string[] FilterOptions =
        new[] { AllFilter }.Concat(All).ToArray();
}
