namespace AssociationAccounting.Domain;

/// <summary>Budget figure per category and year (the "Budget" column of the annual accounts). Positive numbers.</summary>
public class CategoryBudget
{
    public int Id { get; set; }
    public int AccountingYearId { get; set; }
    public int AccountingCategoryId { get; set; }
    public decimal Amount { get; set; }
}
