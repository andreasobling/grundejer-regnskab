using AssociationAccounting.Application.Abstractions;
using AssociationAccounting.Domain;
using Microsoft.EntityFrameworkCore;

namespace AssociationAccounting.Application.Transactions;

public sealed record TransactionFilter(
    DateOnly? From = null,
    DateOnly? To = null,
    int? CategoryId = null,
    CategorizationStatus? Status = null,
    string? Search = null,
    bool OnlyNeedsAction = false,
    bool OnlyMissingVoucher = false);

public sealed record TransactionListItem(
    int Id,
    DateOnly Date,
    string Description,
    decimal Amount,
    string Categories,
    CategorizationStatus Status,
    ConfidenceLevel Confidence,
    string? VoucherNumber,
    decimal Difference,
    bool HasOpenReviews);

public sealed record AllocationInput(int CategoryId, decimal Amount);

public sealed record TransactionUpdate(
    int Id,
    IReadOnlyList<AllocationInput> Allocations,
    string? VoucherNumber,
    string? Comment,
    bool Approve);

public sealed class TransactionService(IAccountingDbContext db, IClock clock)
{
    public async Task<List<TransactionListItem>> GetListAsync(int yearId, TransactionFilter filter, CancellationToken ct = default)
    {
        var query = db.BankTransactions.AsNoTracking().Where(t => t.AccountingYearId == yearId);

        if (filter.From is { } from) query = query.Where(t => t.TransactionDate >= from);
        if (filter.To is { } to) query = query.Where(t => t.TransactionDate <= to);
        if (filter.Status is { } status) query = query.Where(t => t.CategorizationStatus == status);
        if (filter.CategoryId is { } cat) query = query.Where(t => t.Allocations.Any(a => a.AccountingCategoryId == cat));
        if (filter.OnlyNeedsAction) query = query.Where(t => t.CategorizationStatus != CategorizationStatus.ManuallyApproved);
        if (filter.OnlyMissingVoucher) query = query.Where(t => t.VoucherNumber == null || t.VoucherNumber == "");
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim().ToLower();
            query = query.Where(t => t.Description.ToLower().Contains(search)
                                     || (t.AdditionalText != null && t.AdditionalText.ToLower().Contains(search))
                                     || (t.Comment != null && t.Comment.ToLower().Contains(search))
                                     || (t.VoucherNumber != null && t.VoucherNumber.ToLower().Contains(search)));
        }

        var rows = await query
            .OrderBy(t => t.TransactionDate).ThenBy(t => t.SourceRowNumber).ThenBy(t => t.Id)
            .Select(t => new
            {
                t.Id, t.TransactionDate, t.Description, t.Amount, t.CategorizationStatus, t.Confidence, t.VoucherNumber,
                Allocated = t.Allocations.Sum(a => (decimal?)a.Amount) ?? 0m,
                Names = t.Allocations.Select(a => a.AccountingCategory!.Name).ToList(),
                OpenReviews = t.Reviews.Any(r => !r.IsResolved)
            })
            .ToListAsync(ct);

        return rows.Select(r => new TransactionListItem(r.Id, r.TransactionDate, r.Description, r.Amount,
            string.Join(", ", r.Names), r.CategorizationStatus, r.Confidence, r.VoucherNumber, r.Amount - r.Allocated, r.OpenReviews)).ToList();
    }

    public Task<BankTransaction?> GetAsync(int id, CancellationToken ct = default) =>
        db.BankTransactions.AsNoTracking()
            .Include(t => t.Allocations)
            .Include(t => t.Reviews)
            .Include(t => t.AuditEntries)
            .Include(t => t.ImportBatch)
            .SingleOrDefaultAsync(t => t.Id == id, ct);

    /// <summary>Saves allocations, voucher and comment. Approval requires an exact allocation.</summary>
    public async Task UpdateAsync(TransactionUpdate update, CancellationToken ct = default)
    {
        var t = await db.BankTransactions
            .Include(x => x.Allocations)
            .Include(x => x.Reviews)
            .SingleAsync(x => x.Id == update.Id, ct);

        var year = await db.AccountingYears.SingleAsync(y => y.Id == t.AccountingYearId, ct);
        year.EnsureOpen();

        var lines = update.Allocations.Where(a => a.CategoryId != 0 || a.Amount != 0m).ToList();
        if (lines.Any(l => l.CategoryId == 0))
        {
            throw new DomainException("Alle fordelingslinjer skal have en kategori.");
        }

        var before = Describe(t.Allocations);
        db.TransactionAllocations.RemoveRange(t.Allocations);
        t.Allocations.Clear();
        foreach (var line in lines)
        {
            t.Allocations.Add(new TransactionAllocation { AccountingCategoryId = line.CategoryId, Amount = line.Amount });
        }

        var after = Describe(t.Allocations);
        if (before != after)
        {
            t.AuditEntries.Add(new TransactionAuditEntry { Timestamp = clock.UtcNow, Change = $"Fordeling: [{before}] → [{after}]" });
            if (t.CategorizationStatus == CategorizationStatus.ManuallyApproved)
            {
                t.CategorizationStatus = CategorizationStatus.NeedsReview;
            }
        }

        t.VoucherNumber = string.IsNullOrWhiteSpace(update.VoucherNumber) ? null : update.VoucherNumber.Trim();
        t.Comment = string.IsNullOrWhiteSpace(update.Comment) ? null : update.Comment.Trim();

        if (update.Approve)
        {
            t.Approve();
            t.AuditEntries.Add(new TransactionAuditEntry { Timestamp = clock.UtcNow, Change = "Godkendt manuelt" });
        }
        else if (t.CategorizationStatus == CategorizationStatus.Uncategorized && t.Allocations.Count > 0)
        {
            t.CategorizationStatus = CategorizationStatus.NeedsReview;
        }

        await db.SaveChangesAsync(ct);
    }

    public async Task UnapproveAsync(int id, CancellationToken ct = default)
    {
        var t = await db.BankTransactions.SingleAsync(x => x.Id == id, ct);
        var year = await db.AccountingYears.SingleAsync(y => y.Id == t.AccountingYearId, ct);
        year.EnsureOpen();
        t.CategorizationStatus = CategorizationStatus.NeedsReview;
        t.AuditEntries.Add(new TransactionAuditEntry { Timestamp = clock.UtcNow, Change = "Godkendelse fjernet" });
        await db.SaveChangesAsync(ct);
    }

    private static string Describe(IEnumerable<TransactionAllocation> allocations) =>
        string.Join("; ", allocations.OrderBy(a => a.AccountingCategoryId).Select(a => $"{a.AccountingCategoryId}:{a.Amount:0.00}"));
}
