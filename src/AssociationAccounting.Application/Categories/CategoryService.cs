using AssociationAccounting.Application.Abstractions;
using AssociationAccounting.Domain;
using Microsoft.EntityFrameworkCore;

namespace AssociationAccounting.Application.Categories;

public sealed class CategoryService(IAccountingDbContext db)
{
    public Task<List<AccountingCategory>> GetAllAsync(bool activeOnly = false, CancellationToken ct = default) =>
        db.AccountingCategories.AsNoTracking()
            .Where(c => !activeOnly || c.IsActive)
            .OrderBy(c => c.DisplayOrder).ThenBy(c => c.AccountNumber)
            .ToListAsync(ct);

    public async Task<AccountingCategory> SaveAsync(AccountingCategory input, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(input.Name))
        {
            throw new DomainException("Kategorien skal have et navn.");
        }

        if (await db.AccountingCategories.AnyAsync(c => c.AccountNumber == input.AccountNumber && c.Id != input.Id, ct))
        {
            throw new DomainException($"Kontonummer {input.AccountNumber} er allerede i brug.");
        }

        if (input.Role != CategoryRole.None &&
            await db.AccountingCategories.AnyAsync(c => c.Role == input.Role && c.IsActive && c.Id != input.Id, ct))
        {
            throw new DomainException($"En anden aktiv kategori har allerede rollen {input.Role}.");
        }

        AccountingCategory entity;
        if (input.Id == 0)
        {
            entity = new AccountingCategory();
            db.AccountingCategories.Add(entity);
        }
        else
        {
            entity = await db.AccountingCategories.SingleAsync(c => c.Id == input.Id, ct);
        }

        entity.AccountNumber = input.AccountNumber;
        entity.Name = input.Name.Trim();
        entity.Description = input.Description;
        entity.CategoryType = input.CategoryType;
        entity.Role = input.Role;
        entity.DisplayOrder = input.DisplayOrder;
        entity.IsActive = input.IsActive;
        await db.SaveChangesAsync(ct);
        return entity;
    }

    public async Task<Dictionary<int, decimal>> GetBudgetsAsync(int yearId, CancellationToken ct = default) =>
        await db.CategoryBudgets.AsNoTracking()
            .Where(b => b.AccountingYearId == yearId)
            .ToDictionaryAsync(b => b.AccountingCategoryId, b => b.Amount, ct);

    public async Task SetBudgetAsync(int yearId, int categoryId, decimal? amount, CancellationToken ct = default)
    {
        var year = await db.AccountingYears.SingleAsync(y => y.Id == yearId, ct);
        year.EnsureOpen();
        var existing = await db.CategoryBudgets.SingleOrDefaultAsync(b => b.AccountingYearId == yearId && b.AccountingCategoryId == categoryId, ct);
        if (amount is null)
        {
            if (existing is not null) db.CategoryBudgets.Remove(existing);
        }
        else if (existing is null)
        {
            db.CategoryBudgets.Add(new CategoryBudget { AccountingYearId = yearId, AccountingCategoryId = categoryId, Amount = amount.Value });
        }
        else
        {
            existing.Amount = amount.Value;
        }

        await db.SaveChangesAsync(ct);
    }
}
