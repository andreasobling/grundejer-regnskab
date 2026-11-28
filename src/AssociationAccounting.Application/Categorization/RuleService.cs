using AssociationAccounting.Application.Abstractions;
using AssociationAccounting.Domain;
using Microsoft.EntityFrameworkCore;

namespace AssociationAccounting.Application.Categorization;

public sealed record RuleLineInput(int CategoryId, decimal? FixedAmount);

public sealed record RuleInput(
    int Id,
    string Name,
    string MatchText,
    decimal? MatchAmount,
    bool? IncomingOnly,
    bool IsMembershipPayment,
    int Priority,
    bool IsActive,
    IReadOnlyList<RuleLineInput> Lines);

public sealed class RuleService(IAccountingDbContext db)
{
    public Task<List<CategorizationRule>> GetAllAsync(CancellationToken ct = default) =>
        db.CategorizationRules.AsNoTracking().Include(r => r.Lines)
            .OrderByDescending(r => r.Priority).ThenBy(r => r.Name)
            .ToListAsync(ct);

    public async Task<CategorizationRule> SaveAsync(RuleInput input, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(input.MatchText))
        {
            throw new DomainException("Reglen skal have en søgetekst.");
        }

        if (!input.IsMembershipPayment && input.Lines.Count == 0)
        {
            throw new DomainException("Reglen skal have mindst én kategori.");
        }

        if (input.Lines.Count(l => l.FixedAmount is null) > 1)
        {
            throw new DomainException("Kun én linje kan modtage restbeløbet.");
        }

        CategorizationRule rule;
        if (input.Id == 0)
        {
            rule = new CategorizationRule();
            db.CategorizationRules.Add(rule);
        }
        else
        {
            rule = await db.CategorizationRules.Include(r => r.Lines).SingleAsync(r => r.Id == input.Id, ct);
        }

        rule.Name = string.IsNullOrWhiteSpace(input.Name) ? input.MatchText.Trim() : input.Name.Trim();
        rule.MatchText = input.MatchText.Trim();
        rule.MatchAmount = input.MatchAmount;
        rule.IncomingOnly = input.IncomingOnly;
        rule.IsMembershipPayment = input.IsMembershipPayment;
        rule.Priority = input.Priority;
        rule.IsActive = input.IsActive;
        rule.Lines.Clear();
        rule.Lines.AddRange(input.IsMembershipPayment
            ? []
            : input.Lines.Select(l => new CategorizationRuleLine { AccountingCategoryId = l.CategoryId, FixedAmount = l.FixedAmount }));

        await db.SaveChangesAsync(ct);
        return rule;
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var rule = await db.CategorizationRules.SingleAsync(r => r.Id == id, ct);
        db.CategorizationRules.Remove(rule);
        await db.SaveChangesAsync(ct);
    }
}
