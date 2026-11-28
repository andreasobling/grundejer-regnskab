using AssociationAccounting.Domain.Reporting;

namespace AssociationAccounting.Application.Export;

public sealed record ExportTransactionLine(
    DateOnly Date,
    string Description,
    decimal BankAmount,
    int? AccountNumber,
    string? CategoryName,
    decimal? AllocatedAmount,
    string? VoucherNumber,
    string? Comment,
    string Status);

public sealed record AnnualReportData(
    string AssociationName,
    int Year,
    bool IsFinal,
    IReadOnlyList<string> Warnings,
    IncomeStatement Statement,
    BankReconciliation Reconciliation,
    BalanceSheet Balance,
    IReadOnlyList<ExportTransactionLine> Transactions);

public interface IAnnualReportExporter
{
    byte[] Export(AnnualReportData data);
}
