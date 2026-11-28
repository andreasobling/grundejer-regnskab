namespace AssociationAccounting.Domain.Reporting;

public sealed record ClosingIssue(string Message, int? BankTransactionId = null);

public static class YearClosingValidator
{
    public static IReadOnlyList<ClosingIssue> Validate(AccountingYear year, IReadOnlyCollection<BankTransaction> transactions)
    {
        var issues = new List<ClosingIssue>();

        if (!year.IsOpen)
        {
            issues.Add(new ClosingIssue("Året er allerede afsluttet."));
        }

        if (year.ClosingBalance is null)
        {
            issues.Add(new ClosingIssue("Ultimobeholdning ifølge banken er ikke indtastet."));
        }

        if (transactions.Count == 0)
        {
            issues.Add(new ClosingIssue("Der er ingen bankposteringer i året."));
        }

        foreach (var t in transactions.OrderBy(t => t.TransactionDate))
        {
            var label = $"{t.TransactionDate:dd-MM-yyyy} {t.Description} ({t.Amount:N2})";
            if (t.Allocations.Count == 0)
            {
                issues.Add(new ClosingIssue($"Ikke fordelt: {label}", t.Id));
            }
            else if (t.AllocationDifference != 0m)
            {
                issues.Add(new ClosingIssue($"Fordelingsdifference {t.AllocationDifference:N2} kr.: {label}", t.Id));
            }

            if (t.CategorizationStatus != CategorizationStatus.ManuallyApproved)
            {
                issues.Add(new ClosingIssue($"Ikke godkendt: {label}", t.Id));
            }
        }

        var reconciliation = BankReconciliation.Calculate(year.OpeningBalance, transactions.Select(t => t.Amount), year.ClosingBalance);
        if (year.ClosingBalance is not null && !reconciliation.IsReconciled)
        {
            issues.Add(new ClosingIssue($"Bankafstemningen stemmer ikke: difference {reconciliation.Difference:N2} kr."));
        }

        return issues;
    }
}
