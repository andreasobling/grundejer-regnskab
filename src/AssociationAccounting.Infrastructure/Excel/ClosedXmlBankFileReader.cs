using AssociationAccounting.Application.Import;
using ClosedXML.Excel;

namespace AssociationAccounting.Infrastructure.Excel;

/// <summary>
/// Reads the bank export: first worksheet, no header row.
/// Columns: A = booking date, B = text, C = signed amount, D = running balance, E = currency, F = optional extra text.
/// A header row (if present) is detected and skipped.
/// </summary>
public sealed class ClosedXmlBankFileReader : IBankFileReader
{
    public IReadOnlyList<RawBankRow> Read(Stream stream)
    {
        XLWorkbook workbook;
        try
        {
            workbook = new XLWorkbook(stream);
        }
        catch (Exception ex)
        {
            throw new BankFileFormatException($"Filen kunne ikke læses som en Excel-fil (.xlsx): {ex.Message}");
        }

        using (workbook)
        {
            var sheet = workbook.Worksheets.FirstOrDefault()
                ?? throw new BankFileFormatException("Excel-filen indeholder ingen ark.");

            var used = sheet.RangeUsed();
            if (used is null)
            {
                return [];
            }

            if (used.ColumnCount() < 3 && used.LastColumn().ColumnNumber() < 3)
            {
                throw new BankFileFormatException("Filen mangler kolonner. Forventet: Dato, Tekst, Beløb (og evt. Saldo, Valuta).");
            }

            var rows = new List<RawBankRow>();
            foreach (var row in sheet.RowsUsed())
            {
                var n = row.RowNumber();
                if (n == 1 && IsHeader(row))
                {
                    continue;
                }

                if (row.Cells(1, 6).All(c => c.IsEmpty()))
                {
                    continue;
                }

                rows.Add(new RawBankRow(n, Value(row.Cell(1)), Value(row.Cell(2)), Value(row.Cell(3)),
                    Value(row.Cell(4)), Value(row.Cell(5)), Value(row.Cell(6))));
            }

            return rows;
        }
    }

    private static bool IsHeader(IXLRow row) =>
        row.Cell(1).DataType == XLDataType.Text && row.Cell(3).DataType == XLDataType.Text
        && !decimal.TryParse(row.Cell(3).GetString(), out _);

    private static object? Value(IXLCell cell)
    {
        if (cell.IsEmpty()) return null;
        var v = cell.Value;
        return v.Type switch
        {
            XLDataType.DateTime => v.GetDateTime(),
            XLDataType.Number => v.GetNumber(),
            XLDataType.Text => v.GetText(),
            XLDataType.Boolean => v.GetBoolean().ToString(),
            _ => cell.GetFormattedString()
        };
    }
}
