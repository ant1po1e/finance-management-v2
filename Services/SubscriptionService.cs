using TabunganCeritanya.Data;
using TabunganCeritanya.Models;

namespace TabunganCeritanya.Services;

public sealed class SubscriptionService
{
    private const int MaxCatchUpOccurrences = 365;

    private readonly SubscriptionRepository _subscriptions;
    private readonly TransactionRepository _transactions;

    public SubscriptionService(SubscriptionRepository subscriptions, TransactionRepository transactions)
    {
        _subscriptions = subscriptions;
        _transactions = transactions;
    }

    public int ProcessDueSubscriptions()
    {
        var today = DateTime.Today;
        var dueList = _subscriptions.GetDueAutoRecord(today);
        int recordedCount = 0;

        foreach (var sub in dueList)
        {
            var nextDate = sub.NextBillingDate.Date;
            int safety = 0;

            while (nextDate <= today && safety < MaxCatchUpOccurrences)
            {
                var txDate = nextDate == today
                    ? DateTime.Now
                    : nextDate.AddHours(9);

                _transactions.Insert(new Transaction
                {
                    Type = sub.Type,
                    Amount = sub.Amount,
                    Reason = BuildReason(sub),
                    Category = "Subscription",
                    SubscriptionId = sub.Id,
                    Date = txDate
                });

                recordedCount++;
                safety++;
                nextDate = sub.ComputeNextDate(nextDate);
            }

            _subscriptions.UpdateNextBillingDate(sub.Id, nextDate);
        }

        return recordedCount;
    }

    public DateTime RecordNow(Subscription sub)
    {
        _transactions.Insert(new Transaction
        {
            Type = sub.Type,
            Amount = sub.Amount,
            Reason = BuildReason(sub),
            Category = "Subscription",
            SubscriptionId = sub.Id,
            Date = DateTime.Now
        });

        var baseDate = sub.NextBillingDate.Date < DateTime.Today
            ? DateTime.Today
            : sub.NextBillingDate.Date;

        var nextDate = sub.ComputeNextDate(baseDate);
        _subscriptions.UpdateNextBillingDate(sub.Id, nextDate);

        return nextDate;
    }

    private static string BuildReason(Subscription sub) =>
        string.IsNullOrWhiteSpace(sub.Notes)
            ? $"{sub.Name} (Subscription)"
            : $"{sub.Name} — {sub.Notes}";
}
