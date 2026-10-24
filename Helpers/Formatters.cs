using System.Globalization;

namespace TabunganCeritanya.Helpers;

public static class Formatters
{
    public static readonly CultureInfo Id = new("id-ID");
    public static readonly CultureInfo En = new("en-US");

    public static readonly string[] MonthShort =
        { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };

    public static string Number(long value) => value.ToString("N0", Id);

    public static string Rupiah(long value) =>
        value < 0 ? "-Rp " + Number(-value) : "Rp " + Number(value);

    public static string Short(double value)
    {
        double abs = Math.Abs(value);
        if (abs >= 1_000_000_000) return (value / 1_000_000_000).ToString("0.##", En) + "B";
        if (abs >= 1_000_000) return (value / 1_000_000).ToString("0.##", En) + "M";
        if (abs >= 1_000) return (value / 1_000).ToString("0.##", En) + "K";
        return value.ToString("0", En);
    }

    public static string Date(DateTime date) => date.ToString("dd MMM yyyy", En);

    public static string LongDate(DateTime date) => date.ToString("dddd, MMMM d, yyyy", En);

    public static long ParseDigits(string? text)
    {
        if (string.IsNullOrEmpty(text)) return 0;

        var digits = new string(text.Where(char.IsDigit).ToArray());
        if (digits.Length == 0 || digits.Length > 15) return 0;

        return long.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var value) ? value : 0;
    }
}
