namespace AssociationAccounting.Domain;

public class BankTransaction
{
    public int Id { get; set; }
    public int AccountingYearId { get; set; }
    public int ImportBatchId { get; set; }
    public ImportBatch? ImportBatch { get; set; }

    public DateOnly TransactionDate { get; set; }
    public DateOnly? ValueDate { get; set; }

    /// <summary>Description exactly as delivered by the bank.</summary>
    public string Description { get; set; } = "";

    public string? AdditionalText { get; set; }

    /// <summary>Original signed amount. Never modified by allocation.</summary>
    public decimal Amount { get; set; }

    public decimal? BankBalance { get; set; }
    public string? ExternalTransactionId { get; set; }
    public int SourceRowNumber { get; set; }

    public CategorizationStatus CategorizationStatus { get; set; }
    public ConfidenceLevel Confidence { get; set; }
    public string? SuggestionReason { get; set; }

    public string? VoucherNumber { get; set; }
    public string? Comment { get; set; }

    public List<TransactionAllocation> Allocations { get; set; } = [];
    public List<TransactionReview> Reviews { get; set; } = [];
    public List<TransactionAuditEntry> AuditEntries { get; set; } = [];

    public decimal AllocatedAmount => Allocations.Sum(a => a.Amount);

    public decimal AllocationDifference => Amount - AllocatedAmount;

    public bool IsFullyAllocated => Allocations.Count > 0 && AllocationDifference == 0m;

    public bool HasOpenReviews => Reviews.Any(r => !r.IsResolved);

    public void ReplaceAllocations(IEnumerable<(int CategoryId, decimal Amount)> lines)
    {
        Allocations.Clear();
        foreach (var (categoryId, amount) in lines)
        {
            Allocations.Add(new TransactionAllocation { AccountingCategoryId = categoryId, Amount = amount });
        }
    }

    /// <summary>Manual approval requires that allocations add up exactly to the bank amount.</summary>
    public void Approve()
    {
        if (!IsFullyAllocated)
        {
            throw new DomainException(
                $"Posteringen kan ikke godkendes: fordelingen afviger med {AllocationDifference:N2} kr.");
        }

        CategorizationStatus = CategorizationStatus.ManuallyApproved;
        foreach (var review in Reviews)
        {
            review.IsResolved = true;
        }
    }
}

public class TransactionAllocation
{
    public int Id { get; set; }
    public int BankTransactionId { get; set; }
    public int AccountingCategoryId { get; set; }
    public AccountingCategory? AccountingCategory { get; set; }
    public decimal Amount { get; set; }
}

/// <summary>Information-only flag. Never affects the income statement or bank reconciliation.</summary>
public class TransactionReview
{
    public int Id { get; set; }
    public int BankTransactionId { get; set; }
    public ReviewType ReviewType { get; set; }
    public decimal? ExpectedAmount { get; set; }
    public decimal? ActualAmount { get; set; }
    public string? Note { get; set; }
    public bool IsResolved { get; set; }
}

public class TransactionAuditEntry
{
    public int Id { get; set; }
    public int BankTransactionId { get; set; }
    public DateTime Timestamp { get; set; }
    public string Change { get; set; } = "";
}
