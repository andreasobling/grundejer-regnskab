using AssociationAccounting.Domain;
using Microsoft.EntityFrameworkCore;

namespace AssociationAccounting.Application.Abstractions;

/// <summary>Database abstraction used by application services. Implemented by EF Core in Infrastructure.</summary>
public interface IAccountingDbContext
{
    DbSet<AccountingYear> AccountingYears { get; }
    DbSet<AccountingYearSettings> AccountingYearSettings { get; }
    DbSet<AccountingCategory> AccountingCategories { get; }
    DbSet<CategoryBudget> CategoryBudgets { get; }
    DbSet<YearCategorySnapshot> YearCategorySnapshots { get; }
    DbSet<BankTransaction> BankTransactions { get; }
    DbSet<TransactionAllocation> TransactionAllocations { get; }
    DbSet<TransactionReview> TransactionReviews { get; }
    DbSet<TransactionAuditEntry> TransactionAuditEntries { get; }
    DbSet<ImportBatch> ImportBatches { get; }
    DbSet<CategorizationRule> CategorizationRules { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IClock
{
    DateTime UtcNow { get; }
}

public sealed class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}
