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

    public void Export(IReadOnlyList<Transaction> transactions, string path)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Transactions");

        string[] headers = { "ID", "Date", "Type", "Amount (Rp)", "Reason" };
        for (int i = 0; i < headers.Length; i++)
            sheet.Cell(1, i + 1).Value = headers[i];

        var headerRange = sheet.Range(1, 1, 1, headers.Length);
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Font.FontColor = XLColor.White;
        headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml(HeaderColor);
        headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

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

            var amountCell = sheet.Cell(row, 4);
            amountCell.Value = (double)item.SignedAmount;
            amountCell.Style.NumberFormat.Format = "#,##0";
            amountCell.Style.Font.FontColor = XLColor.FromHtml(isExpense ? ExpenseText : IncomeText);

            sheet.Cell(row, 5).Value = item.Reason ?? "";

            row++;
        }

        int lastDataRow = row - 1;
        sheet.Range(1, 1, lastDataRow, headers.Length).SetAutoFilter();

        row++;
        WriteSummary(sheet, row++, "Total Income", income, IncomeText);
        WriteSummary(sheet, row++, "Total Expense", expense, ExpenseText);
        WriteSummary(sheet, row, "Net", income - expense, "#111827");

        sheet.SheetView.FreezeRows(1);
        sheet.Columns().AdjustToContents();

        workbook.SaveAs(path);
    }

    private static void WriteSummary(IXLWorksheet sheet, int row, string label, long value, string colorHtml)
    {
        var labelCell = sheet.Cell(row, 3);
        labelCell.Value = label;
        labelCell.Style.Font.Bold = true;

        var valueCell = sheet.Cell(row, 4);
        valueCell.Value = (double)value;
        valueCell.Style.NumberFormat.Format = "#,##0";
        valueCell.Style.Font.Bold = true;
        valueCell.Style.Font.FontColor = XLColor.FromHtml(colorHtml);
    }
}
