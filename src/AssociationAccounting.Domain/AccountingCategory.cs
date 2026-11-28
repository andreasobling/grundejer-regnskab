namespace AssociationAccounting.Domain;

public class AccountingCategory
{
    public int Id { get; set; }

    /// <summary>Account number from the existing annual accounts (e.g. 1001, 3008).</summary>
    public int AccountNumber { get; set; }

    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public CategoryType CategoryType { get; set; }
    public CategoryRole Role { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Frozen copy of a category and its total at the time a year is closed, so later category edits
/// do not change closed accounts.
/// </summary>
public class YearCategorySnapshot
{
    public int Id { get; set; }
    public int AccountingYearId { get; set; }
    public int AccountingCategoryId { get; set; }
    public int AccountNumber { get; set; }
    public string Name { get; set; } = "";
    public CategoryType CategoryType { get; set; }
    public int DisplayOrder { get; set; }
    public decimal Total { get; set; }
}
