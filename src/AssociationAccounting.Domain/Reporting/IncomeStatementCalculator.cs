namespace AssociationAccounting.Domain.Reporting;

public sealed record CategoryInfo(int Id, int AccountNumber, string Name, CategoryType Type, int DisplayOrder, bool IsActive);

public sealed record AllocationAmount(int CategoryId, decimal Amount);

public sealed record StatementLine(CategoryInfo Category, decimal Amount, decimal? Budget);

/// <summary>
/// Income statement built from allocation lines only. Amounts are presented as positive numbers
/// for normal income and normal expenses (bank sign is flipped for expenses).
/// </summary>
public sealed record IncomeStatement(
    IReadOnlyList<StatementLine> Income,
    IReadOnlyList<StatementLine> Expenses,
    IReadOnlyList<StatementLine> Liabilities)
{
    public decimal TotalIncome => Income.Sum(l => l.Amount);
    public decimal TotalExpenses => Expenses.Sum(l => l.Amount);
    public decimal Result => TotalIncome - TotalExpenses;
    public decimal TotalLiabilities => Liabilities.Sum(l => l.Amount);
    public decimal? BudgetIncome => SumBudget(Income);
    public decimal? BudgetExpenses => SumBudget(Expenses);
    public decimal? BudgetResult => BudgetIncome is null && BudgetExpenses is null ? null : (BudgetIncome ?? 0) - (BudgetExpenses ?? 0);

    private static decimal? SumBudget(IEnumerable<StatementLine> lines) =>
        lines.Any(l => l.Budget.HasValue) ? lines.Sum(l => l.Budget ?? 0m) : null;
}

public static class IncomeStatementCalculator
{
    public static IncomeStatement Calculate(
        IEnumerable<CategoryInfo> categories,
        IEnumerable<AllocationAmount> allocations,
        IReadOnlyDictionary<int, decimal>? budgets = null)
    {
        var totals = allocations
            .GroupBy(a => a.CategoryId)
            .ToDictionary(g => g.Key, g => g.Sum(a => a.Amount));

        var lines = categories
            .Where(c => c.IsActive || totals.ContainsKey(c.Id))
            .OrderBy(c => c.DisplayOrder).ThenBy(c => c.AccountNumber)
            .Select(c =>
            {
                var raw = totals.GetValueOrDefault(c.Id);
                // Income and liabilities are positive when money comes in; expenses positive when money goes out.
                var presented = c.Type == CategoryType.Expense ? -raw : raw;
                decimal? budget = budgets is not null && budgets.TryGetValue(c.Id, out var b) ? b : null;
                return new StatementLine(c, presented, budget);
            })
            .ToList();

        return new IncomeStatement(
            lines.Where(l => l.Category.Type == CategoryType.Income).ToList(),
            lines.Where(l => l.Category.Type == CategoryType.Expense).ToList(),
            lines.Where(l => l.Category.Type == CategoryType.Liability).ToList());
    }
}
