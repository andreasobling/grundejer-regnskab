using AssociationAccounting.Application.Abstractions;
using AssociationAccounting.Domain;
using AssociationAccounting.Domain.Categorization;
using Microsoft.EntityFrameworkCore;

namespace AssociationAccounting.Application.Categorization;

public sealed class CategorizationService(IAccountingDbContext db, CategorizationEngine engine)
{
    /// <summary>
    /// Suggests categorization for all transactions in the year that are not manually approved.
    /// Manually approved transactions are never touched.
    /// </summary>
    public async Task<int> CategorizeYearAsync(int yearId, CancellationToken ct = default)
    {
        var year = await db.AccountingYears.AsNoTracking().Include(y => y.Settings).SingleAsync(y => y.Id == yearId, ct);
        year.EnsureOpen();

        var context = await BuildContextAsync(year, ct);
        var transactions = await db.BankTransactions
            .Include(t => t.Allocations)
            .Include(t => t.Reviews)
            .Where(t => t.AccountingYearId == yearId && t.CategorizationStatus != CategorizationStatus.ManuallyApproved)
            .ToListAsync(ct);

        var duplicates = transactions
            .Where(t => t.Amount > 0)
            .GroupBy(t => (TextNormalizer.Key(t.Description), t.Amount))
            .Where(g => g.Key.Item1.Length > 0 && g.Count() > 1)
            .SelectMany(g => g)
            .Select(t => t.Id)
            .ToHashSet();

        foreach (var t in transactions)
        {
            var suggestion = engine.Suggest(new CategorizationInput(Text(t), t.Amount), context);
            Apply(t, suggestion);

            if (duplicates.Contains(t.Id) && context.IsMembershipCategory(t.Allocations.FirstOrDefault()?.AccountingCategoryId ?? 0))
            {
                t.Reviews.Add(new TransactionReview
                {
                    ReviewType = ReviewType.PossibleDuplicatePayment,
                    ActualAmount = t.Amount,
                    Note = "Samme afsender har indbetalt samme beløb flere gange i året. Begge posteringer bevares."
                });
                t.CategorizationStatus = CategorizationStatus.NeedsReview;
            }
        }

        await db.SaveChangesAsync(ct);
        return transactions.Count;
    }

    public static void Apply(BankTransaction t, CategorizationSuggestion suggestion)
    {
        t.ReplaceAllocations(suggestion.Lines.Select(l => (l.CategoryId, l.Amount)));
        t.Reviews.RemoveAll(r => !r.IsResolved);
        foreach (var review in suggestion.Reviews)
        {
            t.Reviews.Add(new TransactionReview
            {
                ReviewType = review.Type,
                ExpectedAmount = review.ExpectedAmount,
                ActualAmount = review.ActualAmount,
                Note = review.Note
            });
        }

        t.Confidence = suggestion.Confidence;
        t.SuggestionReason = suggestion.Reason;
        t.CategorizationStatus = suggestion.Status;
    }

    public async Task<CategorizationContext> BuildContextAsync(AccountingYear year, CancellationToken ct)
    {
        var categories = await db.AccountingCategories.AsNoTracking().ToListAsync(ct);
        var rules = await db.CategorizationRules.AsNoTracking().Include(r => r.Lines).Where(r => r.IsActive).ToListAsync(ct);

        var history = await db.BankTransactions.AsNoTracking()
            .Where(t => t.CategorizationStatus == CategorizationStatus.ManuallyApproved)
            .Join(db.AccountingYears, t => t.AccountingYearId, y => y.Id, (t, y) => new { t, y.Year })
            .Where(x => x.Year < year.Year)
            .Select(x => new
            {
                x.Year,
                x.t.Description,
                x.t.AdditionalText,
                x.t.Amount,
                Lines = x.t.Allocations.Select(a => new { a.AccountingCategoryId, a.Amount }).ToList()
            })
            .ToListAsync(ct);

        return new CategorizationContext
        {
            Settings = year.Settings,
            Categories = categories,
            Rules = rules,
            History = history.Select(h => new HistoricalTransaction(h.Year, h.Description, h.Amount,
                h.Lines.Select(l => new SuggestedLine(l.AccountingCategoryId, l.Amount)).ToList())).ToList()
        };
    }

    private static string Text(BankTransaction t) =>
        string.IsNullOrEmpty(t.AdditionalText) ? t.Description : $"{t.Description} {t.AdditionalText}";
}
