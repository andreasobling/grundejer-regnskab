using AssociationAccounting.Application.Transactions;
using AssociationAccounting.Domain;

namespace AssociationAccounting.Web.Components.Pages;

/// <summary>UI view-model for editing allocation lines of a bank transaction.</summary>
public sealed class AllocationEditor
{
    public AllocationEditor(BankTransaction transaction)
    {
        Transaction = transaction;
        VoucherNumber = transaction.VoucherNumber;
        Comment = transaction.Comment;
        Lines = transaction.Allocations
            .Select(a => new Line { CategoryId = a.AccountingCategoryId, AmountText = Format.Amount(a.Amount) })
            .ToList();
        if (Lines.Count == 0)
        {
            Lines.Add(new Line { AmountText = Format.Amount(transaction.Amount) });
        }
    }

    public sealed class Line
    {
        public int CategoryId { get; set; }
        public string AmountText { get; set; } = "";
        public decimal Amount => Format.TryParseAmount(AmountText, out var v) ? v : 0m;
    }

    public BankTransaction Transaction { get; }
    public int Id => Transaction.Id;
    public List<Line> Lines { get; }
    public string? VoucherNumber { get; set; }
    public string? Comment { get; set; }

    public decimal AllocatedTotal => Lines.Sum(l => l.Amount);
    public decimal Difference => Transaction.Amount - AllocatedTotal;
    public bool CanApprove => Difference == 0m && Lines.Count > 0 && Lines.All(l => l.CategoryId != 0);

    public void AddLine() => Lines.Add(new Line { AmountText = Format.Amount(Difference) });

    public void PutDifferenceOnLastLine()
    {
        var last = Lines[^1];
        last.AmountText = Format.Amount(last.Amount + Difference);
    }

    public bool TryBuild(out List<AllocationInput> lines, out string? error)
    {
        lines = [];
        foreach (var l in Lines)
        {
            if (!Format.TryParseAmount(l.AmountText, out var amount))
            {
                error = $"Ugyldigt beløb: '{l.AmountText}'";
                return false;
            }

            lines.Add(new AllocationInput(l.CategoryId, amount));
        }

        error = null;
        return true;
    }
}
