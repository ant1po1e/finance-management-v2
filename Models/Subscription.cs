namespace TabunganCeritanya.Models;

public enum BillingCycle
{
    Daily,
    Weekly,
    Monthly,
    Quarterly,
    Yearly
}

public sealed class Subscription
{
    public long Id { get; init; }
    public string Name { get; init; } = "";
    public long Amount { get; init; }
    public TransactionType Type { get; init; } = TransactionType.Expense;
    public BillingCycle Cycle { get; init; } = BillingCycle.Monthly;
    public int Interval { get; init; } = 1;
    public int BillingDay { get; init; } = DateTime.Today.Day;
    public DateTime NextBillingDate { get; init; } = DateTime.Today;
    public bool IsActive { get; init; } = true;
    public bool AutoRecord { get; init; } = true;
    public string? Notes { get; init; }
    public DateTime CreatedAt { get; init; } = DateTime.Now;

    public long SignedAmount => Type == TransactionType.Expense ? -Amount : Amount;

    public int SafeInterval => Math.Max(1, Interval);

    public DateTime ComputeNextDate(DateTime fromDate)
    {
        int step = SafeInterval;
        int anchorDay = BillingDay is >= 1 and <= 31 ? BillingDay : fromDate.Day;

        return Cycle switch
        {
            BillingCycle.Daily => fromDate.Date.AddDays(step),
            BillingCycle.Weekly => fromDate.Date.AddDays(7 * step),
            BillingCycle.Monthly => AddMonthsClamped(fromDate, step, anchorDay),
            BillingCycle.Quarterly => AddMonthsClamped(fromDate, 3 * step, anchorDay),
            BillingCycle.Yearly => AddMonthsClamped(fromDate, 12 * step, anchorDay),
            _ => AddMonthsClamped(fromDate, step, anchorDay)
        };
    }

    public double MonthlyEquivalent()
    {
        double baseMonthly = Cycle switch
        {
            BillingCycle.Daily => Amount * 30.0,
            BillingCycle.Weekly => Amount * (52.0 / 12.0),
            BillingCycle.Monthly => Amount,
            BillingCycle.Quarterly => Amount / 3.0,
            BillingCycle.Yearly => Amount / 12.0,
            _ => Amount
        };

        return baseMonthly / SafeInterval;
    }

    public double YearlyEquivalent()
    {
        double baseYearly = Cycle switch
        {
            BillingCycle.Daily => Amount * 365.0,
            BillingCycle.Weekly => Amount * 52.0,
            BillingCycle.Monthly => Amount * 12.0,
            BillingCycle.Quarterly => Amount * 4.0,
            BillingCycle.Yearly => Amount,
            _ => Amount * 12.0
        };

        return baseYearly / SafeInterval;
    }

    public static string CycleLabel(BillingCycle cycle, int interval = 1)
    {
        int step = Math.Max(1, interval);
        if (step == 1)
        {
            return cycle switch
            {
                BillingCycle.Daily => "Daily",
                BillingCycle.Weekly => "Weekly",
                BillingCycle.Monthly => "Monthly",
                BillingCycle.Quarterly => "Quarterly",
                BillingCycle.Yearly => "Yearly",
                _ => "Monthly"
            };
        }

        return cycle switch
        {
            BillingCycle.Daily => $"Every {step} days",
            BillingCycle.Weekly => $"Every {step} weeks",
            BillingCycle.Monthly => $"Every {step} months",
            BillingCycle.Quarterly => $"Every {step * 3} months",
            BillingCycle.Yearly => $"Every {step} years",
            _ => $"Every {step} months"
        };
    }

    public static string CycleShort(BillingCycle cycle, int interval = 1)
    {
        int step = Math.Max(1, interval);
        if (step == 1)
        {
            return cycle switch
            {
                BillingCycle.Daily => "day",
                BillingCycle.Weekly => "wk",
                BillingCycle.Monthly => "mo",
                BillingCycle.Quarterly => "3 mo",
                BillingCycle.Yearly => "yr",
                _ => "mo"
            };
        }

        return cycle switch
        {
            BillingCycle.Daily => $"{step} d",
            BillingCycle.Weekly => $"{step} wk",
            BillingCycle.Monthly => $"{step} mo",
            BillingCycle.Quarterly => $"{step * 3} mo",
            BillingCycle.Yearly => $"{step} yr",
            _ => $"{step} mo"
        };
    }

    private static DateTime AddMonthsClamped(DateTime fromDate, int months, int billingDay)
    {
        var targetMonth = new DateTime(fromDate.Year, fromDate.Month, 1).AddMonths(months);
        int day = Math.Clamp(billingDay, 1, DateTime.DaysInMonth(targetMonth.Year, targetMonth.Month));
        return new DateTime(targetMonth.Year, targetMonth.Month, day);
    }
}
