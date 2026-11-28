using AssociationAccounting.Application.Export;
using AssociationAccounting.Domain.Reporting;
using ClosedXML.Excel;

namespace AssociationAccounting.Infrastructure.Excel;

/// <summary>
/// Exports the annual accounts with the layout of "Regnskab 2025.xlsx":
/// "Resultatopgørelse", "Balance" (beholdning) and "Posteringer". Totals are Excel formulas.
/// </summary>
public sealed class ClosedXmlAnnualReportExporter : IAnnualReportExporter
{
    public const string StatementSheet = "Resultatopgørelse";
    public const string BalanceSheetName = "Balance";
    public const string TransactionsSheet = "Posteringer";

    private const string AmountFormat = "#,##0.00;[Red]-#,##0.00";
    private const string DateFormat = "dd-mm-yyyy";

    public byte[] Export(AnnualReportData data)
    {
        using var wb = new XLWorkbook();
        wb.Style.Font.FontName = "Calibri";
        wb.Style.Font.FontSize = 11;

        var resultCell = WriteStatement(wb.AddWorksheet(StatementSheet), data);
        WriteBalance(wb.AddWorksheet(BalanceSheetName), data, resultCell);
        WriteTransactions(wb.AddWorksheet(TransactionsSheet), data);

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    private static int WriteHeader(IXLWorksheet ws, AnnualReportData data, string title)
    {
        ws.Cell(1, 2).Value = $"{data.AssociationName.ToUpperInvariant()} - REGNSKAB {data.Year}";
        ws.Cell(1, 2).Style.Font.Bold = true;
        ws.Cell(1, 2).Style.Font.FontSize = 14;
        ws.Cell(3, 2).Value = title;
        ws.Cell(3, 2).Style.Font.Bold = true;

        var row = 4;
        if (!data.IsFinal)
        {
            ws.Cell(row, 2).Value = "FORELØBIGT REGNSKAB – ikke afsluttet" + (data.Warnings.Count > 0 ? $" ({data.Warnings.Count} uafklarede punkter)" : "");
            ws.Cell(row, 2).Style.Font.Bold = true;
            ws.Cell(row, 2).Style.Font.FontColor = XLColor.Red;
            row++;
        }

        return row + 1;
    }

    /// <summary>Returns the address of the "Årets resultat" cell.</summary>
    private static string WriteStatement(IXLWorksheet ws, AnnualReportData data)
    {
        var row = WriteHeader(ws, data, $"Resultatopgørelse for perioden 1. januar - 31. december {data.Year}");
        var hasBudget = data.Statement.BudgetIncome.HasValue || data.Statement.BudgetExpenses.HasValue;

        ws.Cell(row, 1).Value = "Konto nr";
        ws.Cell(row, 3).Value = $"Resultat {data.Year}";
        if (hasBudget) ws.Cell(row, 5).Value = $"Budget {data.Year}";
        ws.Row(row).Style.Font.Bold = true;
        row += 2;

        var (incomeTotal, nextRow) = WriteSection(ws, row, "Indtægter", "Indtægter i alt", data.Statement.Income, hasBudget);
        var (expenseTotal, afterExpenses) = WriteSection(ws, nextRow + 2, "Udgifter", "Udgifter i alt", data.Statement.Expenses, hasBudget);

        row = afterExpenses + 1;
        ws.Cell(row, 2).Value = "Årets resultat";
        ws.Cell(row, 3).FormulaA1 = $"C{incomeTotal}-C{expenseTotal}";
        if (hasBudget) ws.Cell(row, 5).FormulaA1 = $"E{incomeTotal}-E{expenseTotal}";
        StyleTotal(ws.Range(row, 2, row, 5));
        ws.Range(row, 3, row, 5).Style.Border.BottomBorder = XLBorderStyleValues.Double;
        var resultAddress = $"C{row}";

        row += 7;
        ws.Cell(row, 2).Value = "Godkendt af:";
        row += 3;
        ws.Cell(row, 2).Value = "Revisor";
        ws.Cell(row, 5).Value = "Kasserer";

        ws.Column(1).Width = 10;
        ws.Column(2).Width = 42;
        ws.Column(3).Width = 16;
        ws.Column(4).Width = 3;
        ws.Column(5).Width = 16;
        ws.Columns(3, 5).Style.NumberFormat.Format = AmountFormat;
        SetupPrint(ws, XLPageOrientation.Portrait);
        return resultAddress;
    }

    private static (int TotalRow, int NextRow) WriteSection(IXLWorksheet ws, int row, string title, string totalLabel,
        IReadOnlyList<StatementLine> lines, bool hasBudget)
    {
        ws.Cell(row, 2).Value = title;
        ws.Cell(row, 2).Style.Font.Bold = true;
        row++;
        var first = row;
        foreach (var line in lines)
        {
            ws.Cell(row, 1).Value = line.Category.AccountNumber;
            ws.Cell(row, 2).Value = line.Category.Name;
            ws.Cell(row, 3).Value = line.Amount;
            if (hasBudget) ws.Cell(row, 5).Value = line.Budget ?? 0m;
            row++;
        }

        var last = Math.Max(first, row - 1);
        row++;
        ws.Cell(row, 2).Value = totalLabel;
        ws.Cell(row, 3).FormulaA1 = lines.Count == 0 ? "0" : $"SUM(C{first}:C{last})";
        if (hasBudget) ws.Cell(row, 5).FormulaA1 = lines.Count == 0 ? "0" : $"SUM(E{first}:E{last})";
        StyleTotal(ws.Range(row, 2, row, 5));
        return (row, row + 1);
    }

    private static void WriteBalance(IXLWorksheet ws, AnnualReportData data, string resultAddress)
    {
        var row = WriteHeader(ws, data, $"Balance pr. 31. december {data.Year}");
        var r = data.Reconciliation;

        ws.Cell(row, 2).Value = "Aktiver";
        ws.Cell(row, 2).Style.Font.Bold = true;
        row += 2;
        ws.Cell(row, 2).Value = "Bankindestående";
        ws.Cell(row, 5).Value = data.Balance.BankBalance;
        var bankRow = row;
        row += 2;
        ws.Cell(row, 2).Value = "Aktiver i alt";
        ws.Cell(row, 5).FormulaA1 = $"E{bankRow}";
        StyleTotal(ws.Range(row, 2, row, 5));
        var assetsRow = row;

        row += 3;
        ws.Cell(row, 2).Value = "Passiver";
        ws.Cell(row, 2).Style.Font.Bold = true;
        row += 2;
        var firstLiability = row;
        foreach (var line in data.Statement.Liabilities)
        {
            ws.Cell(row, 2).Value = line.Category.Name;
            ws.Cell(row, 5).Value = line.Amount;
            row++;
        }

        var lastLiability = row - 1;
        row++;
        ws.Cell(row, 2).Value = "Egenkapital bank, primo";
        ws.Cell(row, 4).Value = r.OpeningBalance;
        var openingRow = row++;
        ws.Cell(row, 2).Value = "Årets resultat";
        ws.Cell(row, 4).FormulaA1 = $"'{StatementSheet}'!{resultAddress}";
        var resultRow = row++;
        ws.Cell(row, 2).Value = "Egenkapital, ultimo";
        ws.Cell(row, 4).FormulaA1 = $"SUM(D{openingRow}:D{resultRow})";
        ws.Cell(row, 5).FormulaA1 = $"D{row}";
        var equityRow = row;
        row += 2;
        ws.Cell(row, 2).Value = "Passiver i alt";
        ws.Cell(row, 5).FormulaA1 = lastLiability >= firstLiability
            ? $"SUM(E{firstLiability}:E{lastLiability})+E{equityRow}"
            : $"E{equityRow}";
        StyleTotal(ws.Range(row, 2, row, 5));
        var liabilitiesRow = row;
        row += 2;
        ws.Cell(row, 2).Value = "Afstemning (aktiver - passiver)";
        ws.Cell(row, 5).FormulaA1 = $"E{assetsRow}-E{liabilitiesRow}";
        StyleTotal(ws.Range(row, 2, row, 5));

        row += 3;
        ws.Cell(row, 2).Value = "Bankafstemning";
        ws.Cell(row, 2).Style.Font.Bold = true;
        row++;
        ws.Cell(row, 2).Value = "Primobeholdning";
        ws.Cell(row, 5).Value = r.OpeningBalance;
        var pRow = row++;
        ws.Cell(row, 2).Value = "Årets indbetalinger";
        ws.Cell(row, 5).Value = r.TotalIncoming;
        var inRow = row++;
        ws.Cell(row, 2).Value = "Årets udbetalinger";
        ws.Cell(row, 5).Value = -r.TotalOutgoing;
        var outRow = row++;
        ws.Cell(row, 2).Value = "Beregnet ultimobeholdning";
        ws.Cell(row, 5).FormulaA1 = $"SUM(E{pRow}:E{outRow})";
        StyleTotal(ws.Range(row, 2, row, 5));
        var calcRow = row++;
        ws.Cell(row, 2).Value = "Ultimobeholdning ifølge banken";
        if (r.RegisteredClosingBalance is decimal registered) ws.Cell(row, 5).Value = registered;
        else ws.Cell(row, 5).Value = "Ikke indtastet";
        var regRow = row++;
        ws.Cell(row, 2).Value = "Difference";
        ws.Cell(row, 5).FormulaA1 = r.RegisteredClosingBalance.HasValue ? $"E{regRow}-E{calcRow}" : "0";
        StyleTotal(ws.Range(row, 2, row, 5));
        if (!r.IsReconciled)
        {
            ws.Range(row, 2, row, 5).Style.Font.FontColor = XLColor.Red;
        }

        _ = inRow;
        ws.Column(2).Width = 42;
        ws.Column(3).Width = 3;
        ws.Columns(4, 5).Width = 16;
        ws.Columns(4, 5).Style.NumberFormat.Format = AmountFormat;
        SetupPrint(ws, XLPageOrientation.Portrait);
    }

    private static void WriteTransactions(IXLWorksheet ws, AnnualReportData data)
    {
        string[] headers = ["Dato", "Tekst", "Bankbeløb", "Konto nr", "Kategori", "Fordelt beløb", "Bilag", "Kommentar", "Status"];
        for (var i = 0; i < headers.Length; i++)
        {
            ws.Cell(1, i + 1).Value = headers[i];
        }

        var header = ws.Range(1, 1, 1, headers.Length);
        header.Style.Font.Bold = true;
        header.Style.Fill.BackgroundColor = XLColor.LightGray;
        header.Style.Border.BottomBorder = XLBorderStyleValues.Thin;

        var row = 2;
        foreach (var t in data.Transactions)
        {
            ws.Cell(row, 1).Value = t.Date.ToDateTime(TimeOnly.MinValue);
            ws.Cell(row, 2).Value = t.Description;
            ws.Cell(row, 3).Value = t.BankAmount;
            if (t.AccountNumber is int acc) ws.Cell(row, 4).Value = acc;
            ws.Cell(row, 5).Value = t.CategoryName;
            if (t.AllocatedAmount is decimal alloc) ws.Cell(row, 6).Value = alloc;
            ws.Cell(row, 7).Value = t.VoucherNumber;
            ws.Cell(row, 8).Value = t.Comment;
            ws.Cell(row, 9).Value = t.Status;
            if (t.Status != "Godkendt" || t.AllocatedAmount is null)
            {
                ws.Range(row, 1, row, headers.Length).Style.Fill.BackgroundColor = XLColor.FromHtml("#FFF2CC");
            }

            row++;
        }

        if (row > 2)
        {
            ws.Cell(row + 1, 5).Value = "Fordelt i alt";
            ws.Cell(row + 1, 6).FormulaA1 = $"SUM(F2:F{row - 1})";
            StyleTotal(ws.Range(row + 1, 5, row + 1, 6));
            ws.Range(1, 1, row - 1, headers.Length).SetAutoFilter();
        }

        ws.Column(1).Style.DateFormat.Format = DateFormat;
        ws.Column(3).Style.NumberFormat.Format = AmountFormat;
        ws.Column(6).Style.NumberFormat.Format = AmountFormat;
        ws.Column(1).Width = 12;
        ws.Column(2).Width = 40;
        ws.Column(3).Width = 14;
        ws.Column(4).Width = 9;
        ws.Column(5).Width = 34;
        ws.Column(6).Width = 14;
        ws.Column(7).Width = 24;
        ws.Column(8).Width = 30;
        ws.Column(9).Width = 20;
        ws.SheetView.FreezeRows(1);
        SetupPrint(ws, XLPageOrientation.Landscape);
        ws.PageSetup.SetRowsToRepeatAtTop(1, 1);
    }

    private static void StyleTotal(IXLRange range)
    {
        range.Style.Font.Bold = true;
        range.Cells().Where(c => c.Address.ColumnNumber > 2).ToList()
            .ForEach(c => c.Style.Border.TopBorder = XLBorderStyleValues.Thin);
    }

    private static void SetupPrint(IXLWorksheet ws, XLPageOrientation orientation)
    {
        ws.PageSetup.PageOrientation = orientation;
        ws.PageSetup.PaperSize = XLPaperSize.A4Paper;
        ws.PageSetup.FitToPages(1, 0);
    }
}
