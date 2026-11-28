using AssociationAccounting.Application.Abstractions;
using AssociationAccounting.Application.Reporting;
using AssociationAccounting.Domain;
using AssociationAccounting.Domain.Reporting;
using Microsoft.EntityFrameworkCore;

namespace AssociationAccounting.Application.Years;

public sealed record YearSummary(int Id, int Year, YearStatus Status, decimal OpeningBalance, decimal? ClosingBalance);

public sealed class AccountingYearService(IAccountingDbContext db, IClock clock, ReportService reports)
{
    public Task<List<YearSummary>> GetYearsAsync(CancellationToken ct = default) =>
        db.AccountingYears.AsNoTracking()
            .OrderByDescending(y => y.Year)
            .Select(y => new YearSummary(y.Id, y.Year, y.Status, y.OpeningBalance, y.ClosingBalance))
            .ToListAsync(ct);

    public Task<AccountingYear?> GetAsync(int id, CancellationToken ct = default) =>
        db.AccountingYears.AsNoTracking().Include(y => y.Settings).SingleOrDefaultAsync(y => y.Id == id, ct);

    /// <summary>Suggested opening balance for a new year: registered closing balance of the previous year.</summary>
    public async Task<decimal?> SuggestOpeningBalanceAsync(int year, CancellationToken ct = default)
    {
        var previous = await db.AccountingYears.AsNoTracking().SingleOrDefaultAsync(y => y.Year == year - 1, ct);
        return previous?.ClosingBalance;
    }

    public async Task<AccountingYear> CreateAsync(int year, decimal? openingBalance, CancellationToken ct = default)
    {
        if (year is < 2000 or > 2100)
        {
            throw new DomainException("Ugyldigt årstal.");
        }

        if (await db.AccountingYears.AnyAsync(y => y.Year == year, ct))
        {
            throw new DomainException($"Regnskabsåret {year} findes allerede.");
        }

        var previous = await db.AccountingYears.AsNoTracking().Include(y => y.Settings)
            .Where(y => y.Year < year).OrderByDescending(y => y.Year).FirstOrDefaultAsync(ct);

        var entity = new AccountingYear
        {
            Year = year,
            OpeningBalance = openingBalance ?? (previous?.Year == year - 1 ? previous.ClosingBalance ?? 0m : 0m),
            Settings = new AccountingYearSettings
            {
                MembershipFee = previous?.Settings?.MembershipFee ?? 0m,
                PostageFee = previous?.Settings?.PostageFee ?? 0m,
                ReminderFee = previous?.Settings?.ReminderFee ?? 0m
            }
        };

        db.AccountingYears.Add(entity);
        await db.SaveChangesAsync(ct);
        return entity;
    }

    public async Task UpdateBalancesAsync(int id, decimal openingBalance, decimal? closingBalance, CancellationToken ct = default)
    {
        var year = await db.AccountingYears.SingleAsync(y => y.Id == id, ct);
        year.EnsureOpen();
        year.OpeningBalance = openingBalance;
        year.ClosingBalance = closingBalance;
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateSettingsAsync(int id, decimal membershipFee, decimal postageFee, decimal reminderFee, CancellationToken ct = default)
    {
        if (membershipFee < 0 || postageFee < 0 || reminderFee < 0)
        {
            throw new DomainException("Satser kan ikke være negative.");
        }

        var year = await db.AccountingYears.Include(y => y.Settings).SingleAsync(y => y.Id == id, ct);
        year.EnsureOpen();
        year.Settings ??= new AccountingYearSettings();
        year.Settings.MembershipFee = membershipFee;
        year.Settings.PostageFee = postageFee;
        year.Settings.ReminderFee = reminderFee;
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<ClosingIssue>> GetClosingIssuesAsync(int id, CancellationToken ct = default)
    {
        var year = await db.AccountingYears.AsNoTracking().SingleAsync(y => y.Id == id, ct);
        var transactions = await db.BankTransactions.AsNoTracking()
            .Include(t => t.Allocations)
            .Where(t => t.AccountingYearId == id)
            .ToListAsync(ct);
        return YearClosingValidator.Validate(year, transactions);
    }

    /// <summary>Closes the year and freezes category names and totals so later category edits do not alter it.</summary>
    public async Task<IReadOnlyList<ClosingIssue>> CloseAsync(int id, CancellationToken ct = default)
    {
        var issues = await GetClosingIssuesAsync(id, ct);
        if (issues.Count > 0)
        {
            return issues;
        }

        var statement = await reports.GetIncomeStatementAsync(id, ct);
        var year = await db.AccountingYears.Include(y => y.CategorySnapshots).SingleAsync(y => y.Id == id, ct);
        year.CategorySnapshots.Clear();
        foreach (var line in statement.Income.Concat(statement.Expenses).Concat(statement.Liabilities))
        {
            year.CategorySnapshots.Add(new YearCategorySnapshot
            {
                AccountingCategoryId = line.Category.Id,
                AccountNumber = line.Category.AccountNumber,
                Name = line.Category.Name,
                CategoryType = line.Category.Type,
                DisplayOrder = line.Category.DisplayOrder,
                Total = line.Amount
            });
        }

        year.Close(clock.UtcNow);
        await db.SaveChangesAsync(ct);
        return [];
    }

    public async Task ReopenAsync(int id, bool confirmed, CancellationToken ct = default)
    {
        if (!confirmed)
        {
            throw new DomainException("Genåbning kræver eksplicit bekræftelse.");
        }

        var year = await db.AccountingYears.Include(y => y.CategorySnapshots).SingleAsync(y => y.Id == id, ct);
        year.Reopen();
        await db.SaveChangesAsync(ct);
    }
}
