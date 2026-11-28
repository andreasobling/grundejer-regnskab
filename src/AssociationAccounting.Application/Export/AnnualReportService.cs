using AssociationAccounting.Application.Abstractions;
using AssociationAccounting.Application.Reporting;
using AssociationAccounting.Application.Years;
using AssociationAccounting.Domain;
using Microsoft.EntityFrameworkCore;

namespace AssociationAccounting.Application.Export;

public sealed class ExportOptions
{
    public string AssociationName { get; set; } = "Grundejerforeningen Niverød Park Nord";
}

public sealed class AnnualReportService(
    IAccountingDbContext db,
    ReportService reports,
    AccountingYearService years,
    IAnnualReportExporter exporter,
    ExportOptions options)
{
    public async Task<AnnualReportData> BuildAsync(int yearId, CancellationToken ct = default)
    {
        var year = await db.AccountingYears.AsNoTracking().SingleAsync(y => y.Id == yearId, ct);
        var statement = await reports.GetIncomeStatementAsync(yearId, ct);
        var reconciliation = await reports.GetReconciliationAsync(yearId, ct);
        var balance = await reports.GetBalanceSheetAsync(yearId, ct);

        var transactions = await db.BankTransactions.AsNoTracking()
            .Where(t => t.AccountingYearId == yearId)
            .Include(t => t.Allocations).ThenInclude(a => a.AccountingCategory)
            .OrderBy(t => t.TransactionDate).ThenBy(t => t.SourceRowNumber).ThenBy(t => t.Id)
            .ToListAsync(ct);

        var lines = new List<ExportTransactionLine>();
        foreach (var t in transactions)
        {
            var status = StatusText(t.CategorizationStatus);
            if (t.Allocations.Count == 0)
            {
                lines.Add(new ExportTransactionLine(t.TransactionDate, t.Description, t.Amount, null, "IKKE FORDELT", null, t.VoucherNumber, t.Comment, status));
                continue;
            }

            foreach (var a in t.Allocations.OrderBy(a => a.AccountingCategory?.DisplayOrder))
            {
                lines.Add(new ExportTransactionLine(t.TransactionDate, t.Description, t.Amount,
                    a.AccountingCategory?.AccountNumber, a.AccountingCategory?.Name, a.Amount, t.VoucherNumber, t.Comment, status));
            }
        }

        var warnings = year.IsOpen
            ? (await years.GetClosingIssuesAsync(yearId, ct)).Select(i => i.Message).ToList()
            : [];

        return new AnnualReportData(options.AssociationName, year.Year, !year.IsOpen && warnings.Count == 0,
            warnings, statement, reconciliation, balance, lines);
    }

    public async Task<byte[]> ExportAsync(int yearId, CancellationToken ct = default) =>
        exporter.Export(await BuildAsync(yearId, ct));

    public static string StatusText(CategorizationStatus status) => status switch
    {
        CategorizationStatus.Uncategorized => "Ikke kategoriseret",
        CategorizationStatus.AutoSuggested => "Automatisk foreslået",
        CategorizationStatus.ManuallyApproved => "Godkendt",
        CategorizationStatus.NeedsReview => "Kræver gennemgang",
        _ => status.ToString()
    };
}
