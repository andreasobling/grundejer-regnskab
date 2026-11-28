using AssociationAccounting.Application.Abstractions;
using AssociationAccounting.Domain;
using AssociationAccounting.Domain.Reporting;
using Microsoft.EntityFrameworkCore;

namespace AssociationAccounting.Application.Reporting;

public sealed record DrillDownLine(int BankTransactionId, DateOnly Date, string Description, decimal BankAmount, decimal AllocatedAmount, string? VoucherNumber);

public sealed record DashboardData(
    int TransactionCount,
    int ApprovedCount,
    int NeedsActionCount,
    IncomeStatement Statement,
    BankReconciliation Reconciliation);

public sealed class ReportService(IAccountingDbContext db)
{
    public async Task<IncomeStatement> GetIncomeStatementAsync(int yearId, CancellationToken ct = default)
    {
        var year = await db.AccountingYears.AsNoTracking().Include(y => y.CategorySnapshots).SingleAsync(y => y.Id == yearId, ct);
        var budgets = await db.CategoryBudgets.AsNoTracking().Where(b => b.AccountingYearId == yearId)
            .ToDictionaryAsync(b => b.AccountingCategoryId, b => b.Amount, ct);

        if (!year.IsOpen && year.CategorySnapshots.Count > 0)
        {
            // Closed years use the frozen snapshot so later category changes do not alter them.
            var snapCategories = year.CategorySnapshots.Select(s =>
                new CategoryInfo(s.AccountingCategoryId, s.AccountNumber, s.Name, s.CategoryType, s.DisplayOrder, true)).ToList();
            var snapAmounts = year.CategorySnapshots.Select(s =>
                new AllocationAmount(s.AccountingCategoryId, s.CategoryType == CategoryType.Expense ? -s.Total : s.Total));
            return IncomeStatementCalculator.Calculate(snapCategories, snapAmounts, budgets);
        }

        var categories = await db.AccountingCategories.AsNoTracking()
            .Select(c => new CategoryInfo(c.Id, c.AccountNumber, c.Name, c.CategoryType, c.DisplayOrder, c.IsActive))
            .ToListAsync(ct);

        var allocations = await db.TransactionAllocations.AsNoTracking()
            .Where(a => db.BankTransactions.Any(t => t.Id == a.BankTransactionId && t.AccountingYearId == yearId))
            .Select(a => new AllocationAmount(a.AccountingCategoryId, a.Amount))
            .ToListAsync(ct);

        return IncomeStatementCalculator.Calculate(categories, allocations, budgets);
    }

    public async Task<BankReconciliation> GetReconciliationAsync(int yearId, CancellationToken ct = default)
    {
        var year = await db.AccountingYears.AsNoTracking().SingleAsync(y => y.Id == yearId, ct);
        var amounts = await db.BankTransactions.AsNoTracking()
            .Where(t => t.AccountingYearId == yearId)
            .Select(t => t.Amount)
            .ToListAsync(ct);
        return BankReconciliation.Calculate(year.OpeningBalance, amounts, year.ClosingBalance);
    }

    public async Task<BalanceSheet> GetBalanceSheetAsync(int yearId, CancellationToken ct = default)
    {
        var statement = await GetIncomeStatementAsync(yearId, ct);
        var reconciliation = await GetReconciliationAsync(yearId, ct);
        var bank = reconciliation.RegisteredClosingBalance ?? reconciliation.CalculatedClosingBalance;
        return new BalanceSheet(bank, statement.TotalLiabilities, reconciliation.OpeningBalance, statement.Result);
    }

    public Task<List<DrillDownLine>> GetCategoryLinesAsync(int yearId, int categoryId, CancellationToken ct = default) =>
        db.TransactionAllocations.AsNoTracking()
            .Where(a => a.AccountingCategoryId == categoryId)
            .Join(db.BankTransactions.Where(t => t.AccountingYearId == yearId), a => a.BankTransactionId, t => t.Id,
                (a, t) => new DrillDownLine(t.Id, t.TransactionDate, t.Description, t.Amount, a.Amount, t.VoucherNumber))
            .OrderBy(l => l.Date)
            .ToListAsync(ct);

    public async Task<DashboardData> GetDashboardAsync(int yearId, CancellationToken ct = default)
    {
        var statuses = await db.BankTransactions.AsNoTracking()
            .Where(t => t.AccountingYearId == yearId)
            .Select(t => t.CategorizationStatus)
            .ToListAsync(ct);

        return new DashboardData(
            statuses.Count,
            statuses.Count(s => s == CategorizationStatus.ManuallyApproved),
            statuses.Count(s => s != CategorizationStatus.ManuallyApproved),
            await GetIncomeStatementAsync(yearId, ct),
            await GetReconciliationAsync(yearId, ct));
    }
}
