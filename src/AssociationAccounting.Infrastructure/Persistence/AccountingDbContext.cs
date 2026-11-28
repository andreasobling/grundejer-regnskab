using AssociationAccounting.Application.Abstractions;
using AssociationAccounting.Domain;
using Microsoft.EntityFrameworkCore;

namespace AssociationAccounting.Infrastructure.Persistence;

public sealed class AccountingDbContext(DbContextOptions<AccountingDbContext> options) : DbContext(options), IAccountingDbContext
{
    public DbSet<AccountingYear> AccountingYears => Set<AccountingYear>();
    public DbSet<AccountingYearSettings> AccountingYearSettings => Set<AccountingYearSettings>();
    public DbSet<AccountingCategory> AccountingCategories => Set<AccountingCategory>();
    public DbSet<CategoryBudget> CategoryBudgets => Set<CategoryBudget>();
    public DbSet<YearCategorySnapshot> YearCategorySnapshots => Set<YearCategorySnapshot>();
    public DbSet<BankTransaction> BankTransactions => Set<BankTransaction>();
    public DbSet<TransactionAllocation> TransactionAllocations => Set<TransactionAllocation>();
    public DbSet<TransactionReview> TransactionReviews => Set<TransactionReview>();
    public DbSet<TransactionAuditEntry> TransactionAuditEntries => Set<TransactionAuditEntry>();
    public DbSet<ImportBatch> ImportBatches => Set<ImportBatch>();
    public DbSet<CategorizationRule> CategorizationRules => Set<CategorizationRule>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<decimal>().HavePrecision(14, 2);
        configurationBuilder.Properties<string>().HaveMaxLength(500);
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<AccountingYear>(e =>
        {
            e.HasIndex(x => x.Year).IsUnique();
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.HasOne(x => x.Settings).WithOne().HasForeignKey<AccountingYearSettings>(s => s.AccountingYearId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Transactions).WithOne().HasForeignKey(t => t.AccountingYearId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.CategorySnapshots).WithOne().HasForeignKey(s => s.AccountingYearId).OnDelete(DeleteBehavior.Cascade);
            e.Ignore(x => x.IsOpen);
            e.Ignore(x => x.StartDate);
            e.Ignore(x => x.EndDate);
        });

        b.Entity<AccountingYearSettings>().HasIndex(x => x.AccountingYearId).IsUnique();

        b.Entity<AccountingCategory>(e =>
        {
            e.HasIndex(x => x.AccountNumber).IsUnique();
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.CategoryType).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Role).HasConversion<string>().HasMaxLength(20);
        });

        b.Entity<CategoryBudget>(e =>
        {
            e.HasIndex(x => new { x.AccountingYearId, x.AccountingCategoryId }).IsUnique();
            e.HasOne<AccountingYear>().WithMany().HasForeignKey(x => x.AccountingYearId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<AccountingCategory>().WithMany().HasForeignKey(x => x.AccountingCategoryId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<YearCategorySnapshot>(e =>
        {
            e.Property(x => x.CategoryType).HasConversion<string>().HasMaxLength(20);
            e.HasOne<AccountingCategory>().WithMany().HasForeignKey(x => x.AccountingCategoryId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<ImportBatch>(e =>
        {
            e.Property(x => x.Errors).HasMaxLength(20000);
            e.HasOne<AccountingYear>().WithMany().HasForeignKey(x => x.AccountingYearId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<BankTransaction>(e =>
        {
            e.Property(x => x.Comment).HasMaxLength(2000);
            e.Property(x => x.AdditionalText).HasMaxLength(2000);
            e.Property(x => x.CategorizationStatus).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.Confidence).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => new { x.AccountingYearId, x.TransactionDate });
            e.HasOne(x => x.ImportBatch).WithMany().HasForeignKey(x => x.ImportBatchId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Allocations).WithOne().HasForeignKey(a => a.BankTransactionId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.Reviews).WithOne().HasForeignKey(r => r.BankTransactionId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.AuditEntries).WithOne().HasForeignKey(r => r.BankTransactionId).OnDelete(DeleteBehavior.Cascade);
            e.Ignore(x => x.AllocatedAmount);
            e.Ignore(x => x.AllocationDifference);
            e.Ignore(x => x.IsFullyAllocated);
            e.Ignore(x => x.HasOpenReviews);
        });

        b.Entity<TransactionAllocation>()
            .HasOne(x => x.AccountingCategory).WithMany().HasForeignKey(x => x.AccountingCategoryId).OnDelete(DeleteBehavior.Restrict);

        b.Entity<TransactionReview>(e =>
        {
            e.Property(x => x.ReviewType).HasConversion<string>().HasMaxLength(40);
            e.Property(x => x.Note).HasMaxLength(1000);
        });

        b.Entity<TransactionAuditEntry>().Property(x => x.Change).HasMaxLength(2000);

        b.Entity<CategorizationRule>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.MatchText).HasMaxLength(200);
            e.HasMany(x => x.Lines).WithOne().HasForeignKey(l => l.CategorizationRuleId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<CategorizationRuleLine>()
            .HasOne<AccountingCategory>().WithMany().HasForeignKey(x => x.AccountingCategoryId).OnDelete(DeleteBehavior.Restrict);
    }
}
