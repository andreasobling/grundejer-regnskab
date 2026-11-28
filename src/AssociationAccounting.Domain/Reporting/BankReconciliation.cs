namespace AssociationAccounting.Domain.Reporting;

/// <summary>Bank reconciliation. Uses actual bank movements only – never allocations or review flags.</summary>
public sealed record BankReconciliation(
    decimal OpeningBalance,
    decimal TotalIncoming,
    decimal TotalOutgoing,
    decimal? RegisteredClosingBalance)
{
    public decimal CalculatedClosingBalance => OpeningBalance + TotalIncoming - TotalOutgoing;

    public decimal? Difference => RegisteredClosingBalance - CalculatedClosingBalance;

    public bool IsReconciled => Difference == 0m;

    public static BankReconciliation Calculate(decimal openingBalance, IEnumerable<decimal> bankAmounts, decimal? registeredClosing)
    {
        var list = bankAmounts.ToList();
        return new BankReconciliation(
            openingBalance,
            list.Where(a => a > 0).Sum(),
            -list.Where(a => a < 0).Sum(),
            registeredClosing);
    }
}

/// <summary>
/// Balance sheet following the 2025 layout: assets = bank; liabilities = liability categories
/// (e.g. prepaid membership); equity = opening balance + result.
/// </summary>
public sealed record BalanceSheet(decimal BankBalance, decimal Liabilities, decimal OpeningEquity, decimal Result)
{
    public decimal TotalAssets => BankBalance;
    public decimal ClosingEquity => OpeningEquity + Result;
    public decimal TotalLiabilitiesAndEquity => Liabilities + ClosingEquity;
    public decimal Check => TotalAssets - TotalLiabilitiesAndEquity;
}
