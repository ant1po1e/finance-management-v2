using ClosedXML.Excel;
using TabunganCeritanya.Models;

namespace TabunganCeritanya.Services;

public sealed class ExcelExportService
{
    private const string HeaderColor = "#4F46E5";
    private const string IncomeFill = "#D1FAE5";
    private const string IncomeText = "#047857";
    private const string ExpenseFill = "#FFE4E6";
    private const string ExpenseText = "#BE123C";

    public void Export(IReadOnlyList<Transaction> transactions, string path,
        IReadOnlyList<Subscription>? subscriptions = null,
        IReadOnlyDictionary<long, (long Total, int Count)>? subscriptionTotals = null)
    {
        using var workbook = new XLWorkbook();
        WriteTransactionsSheet(workbook, transactions);

        if (subscriptions is { Count: > 0 })
            WriteSubscriptionsSheet(workbook, subscriptions, subscriptionTotals);

        workbook.SaveAs(path);
    }

    public void ExportSubscriptions(IReadOnlyList<Subscription> subscriptions,
        IReadOnlyDictionary<long, (long Total, int Count)>? subscriptionTotals, string path)
    {
        using var workbook = new XLWorkbook();
        WriteSubscriptionsSheet(workbook, subscriptions, subscriptionTotals);
        workbook.SaveAs(path);
    }

    private static void WriteTransactionsSheet(XLWorkbook workbook, IReadOnlyList<Transaction> transactions)
    {
        var sheet = workbook.Worksheets.Add("Transactions");

        string[] headers = { "ID", "Date", "Type", "Category", "Amount (Rp)", "Reason" };
        for (int i = 0; i < headers.Length; i++)
            sheet.Cell(1, i + 1).Value = headers[i];

        StyleHeader(sheet.Range(1, 1, 1, headers.Length));

        int row = 2;
        long income = 0;
        long expense = 0;

        foreach (var item in transactions)
        {
            bool isExpense = item.Type == TransactionType.Expense;
            if (isExpense) expense += item.Amount; else income += item.Amount;

            sheet.Cell(row, 1).Value = (double)item.Id;

            sheet.Cell(row, 2).Value = item.Date;
            sheet.Cell(row, 2).Style.DateFormat.Format = "dd mmm yyyy HH:mm";

            var typeCell = sheet.Cell(row, 3);
            typeCell.Value = isExpense ? "Expense" : "Income";
            typeCell.Style.Fill.BackgroundColor = XLColor.FromHtml(isExpense ? ExpenseFill : IncomeFill);
            typeCell.Style.Font.FontColor = XLColor.FromHtml(isExpense ? ExpenseText : IncomeText);
            typeCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            sheet.Cell(row, 4).Value = string.IsNullOrWhiteSpace(item.Category) ? "" : item.Category;

            var amountCell = sheet.Cell(row, 5);
            amountCell.Value = (double)item.SignedAmount;
            amountCell.Style.NumberFormat.Format = "#,##0";
            amountCell.Style.Font.FontColor = XLColor.FromHtml(isExpense ? ExpenseText : IncomeText);

            sheet.Cell(row, 6).Value = item.Reason ?? "";

            row++;
        }

        int lastDataRow = Math.Max(1, row - 1);
        sheet.Range(1, 1, lastDataRow, headers.Length).SetAutoFilter();

        row++;
        WriteSummary(sheet, row++, 4, 5, "Total Income", income, IncomeText);
        WriteSummary(sheet, row++, 4, 5, "Total Expense", expense, ExpenseText);
        WriteSummary(sheet, row, 4, 5, "Net", income - expense, "#111827");

        sheet.SheetView.FreezeRows(1);
        sheet.Columns().AdjustToContents();
    }

    private static void WriteSubscriptionsSheet(XLWorkbook workbook, IReadOnlyList<Subscription> subscriptions,
        IReadOnlyDictionary<long, (long Total, int Count)>? totals)
    {
        var sheet = workbook.Worksheets.Add("Subscriptions");

        string[] headers =
        {
            "Name", "Type", "Cycle", "Amount (Rp)", "Next Billing", "Status", "Auto-Record",
            "Total Paid (Rp)", "Payments", "Notes"
        };

        for (int i = 0; i < headers.Length; i++)
            sheet.Cell(1, i + 1).Value = headers[i];

        StyleHeader(sheet.Range(1, 1, 1, headers.Length));

        int row = 2;
        double estMonthly = 0;
        double estYearly = 0;

        foreach (var sub in subscriptions)
        {
            bool isExpense = sub.Type == TransactionType.Expense;
            if (sub.IsActive && isExpense)
            {
                estMonthly += sub.MonthlyEquivalent();
                estYearly += sub.YearlyEquivalent();
            }

            sheet.Cell(row, 1).Value = sub.Name;

            var typeCell = sheet.Cell(row, 2);
            typeCell.Value = isExpense ? "Expense" : "Income";
            typeCell.Style.Fill.BackgroundColor = XLColor.FromHtml(isExpense ? ExpenseFill : IncomeFill);
            typeCell.Style.Font.FontColor = XLColor.FromHtml(isExpense ? ExpenseText : IncomeText);
            typeCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            sheet.Cell(row, 3).Value = Subscription.CycleLabel(sub.Cycle, sub.Interval);

            var amountCell = sheet.Cell(row, 4);
            amountCell.Value = (double)sub.SignedAmount;
            amountCell.Style.NumberFormat.Format = "#,##0";
            amountCell.Style.Font.FontColor = XLColor.FromHtml(isExpense ? ExpenseText : IncomeText);

            sheet.Cell(row, 5).Value = sub.NextBillingDate;
            sheet.Cell(row, 5).Style.DateFormat.Format = "dd mmm yyyy";

            sheet.Cell(row, 6).Value = sub.IsActive ? "Active" : "Paused";
            sheet.Cell(row, 7).Value = sub.AutoRecord ? "Yes" : "No";

            var stats = totals is not null && totals.TryGetValue(sub.Id, out var pair) ? pair : (Total: 0L, Count: 0);
            var paidCell = sheet.Cell(row, 8);
            paidCell.Value = (double)stats.Total;
            paidCell.Style.NumberFormat.Format = "#,##0";

            sheet.Cell(row, 9).Value = stats.Count;
            sheet.Cell(row, 10).Value = sub.Notes ?? "";

            row++;
        }

        int lastDataRow = Math.Max(1, row - 1);
        sheet.Range(1, 1, lastDataRow, headers.Length).SetAutoFilter();

        row++;
        WriteSummary(sheet, row++, 3, 4, "Est. Monthly Expense", (long)Math.Round(estMonthly), ExpenseText);
        WriteSummary(sheet, row, 3, 4, "Est. Yearly Expense", (long)Math.Round(estYearly), ExpenseText);

        sheet.SheetView.FreezeRows(1);
        sheet.Columns().AdjustToContents();
    }

    private static void StyleHeader(IXLRange headerRange)
    {
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Font.FontColor = XLColor.White;
        headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml(HeaderColor);
        headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
    }

    private static void WriteSummary(IXLWorksheet sheet, int row, int labelCol, int valueCol,
        string label, long value, string colorHtml)
    {
        var labelCell = sheet.Cell(row, labelCol);
        labelCell.Value = label;
        labelCell.Style.Font.Bold = true;

        var valueCell = sheet.Cell(row, valueCol);
        valueCell.Value = (double)value;
        valueCell.Style.NumberFormat.Format = "#,##0";
        valueCell.Style.Font.Bold = true;
        valueCell.Style.Font.FontColor = XLColor.FromHtml(colorHtml);
    }
}
