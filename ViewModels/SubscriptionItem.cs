using TabunganCeritanya.Helpers;
using TabunganCeritanya.Models;

namespace TabunganCeritanya.ViewModels;

public sealed class SubscriptionItem
{
    public SubscriptionItem(Subscription model, long totalPaid = 0, int paymentCount = 0)
    {
        Model = model;
        TotalPaid = totalPaid;
        PaymentCount = paymentCount;
    }

    public Subscription Model { get; }
    public long TotalPaid { get; }
    public int PaymentCount { get; }

    public string Name => Model.Name;
    public string? Notes => Model.Notes;
    public bool HasNotes => !string.IsNullOrWhiteSpace(Model.Notes);
    public bool HasPayments => PaymentCount > 0;

    public bool IsExpense => Model.Type == TransactionType.Expense;
    public bool IsActive => Model.IsActive;
    public bool IsPaused => !Model.IsActive;
    public bool AutoRecord => Model.AutoRecord;

    public string CycleText => Subscription.CycleLabel(Model.Cycle, Model.Interval);

    public string AmountText => (IsExpense ? "-" : "+") + Formatters.Rupiah(Model.Amount);

    public string CycleSuffix => "/" + Subscription.CycleShort(Model.Cycle, Model.Interval);

    public string TotalPaidText => PaymentCount == 1
        ? $"Total: {Formatters.Rupiah(TotalPaid)} (1×)"
        : $"Total: {Formatters.Rupiah(TotalPaid)} ({PaymentCount}×)";

    public string SubtitleText
    {
        get
        {
            string mode = Model.IsActive
                ? (Model.AutoRecord ? "Auto-record" : "Manual")
                : "Paused";

            return HasNotes ? $"{mode} · {Model.Notes}" : mode;
        }
    }

    public string NextBillingText
    {
        get
        {
            if (!Model.IsActive)
                return "Paused";

            int days = (Model.NextBillingDate.Date - DateTime.Today).Days;
            string formatted = Formatters.Date(Model.NextBillingDate);

            return days switch
            {
                < -1 => $"Overdue {-days} days · {formatted}",
                -1 => $"Overdue 1 day · {formatted}",
                0 => $"Due today · {formatted}",
                1 => $"Due tomorrow · {formatted}",
                <= 7 => $"In {days} days · {formatted}",
                _ => $"Next: {formatted}"
            };
        }
    }

    public bool IsOverdue => Model.IsActive && Model.NextBillingDate.Date < DateTime.Today;

    public bool IsDueToday => Model.IsActive && Model.NextBillingDate.Date == DateTime.Today;

    public string ToggleActiveTooltip => Model.IsActive ? "Pause subscription" : "Resume subscription";
}
