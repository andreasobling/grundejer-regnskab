namespace AssociationAccounting.Domain.Membership;

public sealed record MembershipLine(CategoryRole Role, decimal Amount);

public sealed record MembershipReview(ReviewType Type, decimal? ExpectedAmount, decimal ActualAmount, string Note);

/// <summary>
/// Result of splitting a membership payment. <see cref="Lines"/> are the accounting allocations
/// (always summing to the bank amount, or empty when no safe split exists). <see cref="Reviews"/> are
/// information-only and never booked.
/// </summary>
public sealed record MembershipSplit(
    IReadOnlyList<MembershipLine> Lines,
    IReadOnlyList<MembershipReview> Reviews,
    bool RequiresManualReview,
    string Explanation)
{
    public bool HasLines => Lines.Count > 0;
}

/// <summary>
/// Splits an incoming payment that is known to be a membership payment, using the year's rates.
/// Principle: book actual receipts only. Missing amounts are never booked.
/// </summary>
public static class MembershipFeeSplitter
{
    public static MembershipSplit Split(decimal amount, AccountingYearSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var fee = settings.MembershipFee;

        if (amount <= 0m || fee <= 0m)
        {
            return new MembershipSplit([], [new MembershipReview(ReviewType.UnknownPayment, null, amount,
                "Negativt beløb eller manglende kontingentsats – kan ikke fordeles automatisk som kontingent.")],
                true, "Ikke en almindelig kontingentindbetaling.");
        }

        if (amount < fee)
        {
            return new MembershipSplit(
                [new MembershipLine(CategoryRole.MembershipFee, amount)],
                [new MembershipReview(ReviewType.PossibleUnderpayment, fee, amount,
                    $"Mulig underbetaling: {fee - amount:N2} kr. mindre end kontingentet. Kun information – bogføres ikke.")],
                false,
                "Hele det indbetalte beløb bogføres som kontingent (mulig underbetaling).");
        }

        var combinations = Combinations(settings).Where(c => c.Total == amount).ToList();

        if (combinations.Count == 1)
        {
            var lines = combinations[0].Lines.Where(l => l.Amount != 0m).ToList();
            var text = lines.Count == 1
                ? "Beløbet svarer til kontingentet."
                : "Beløbet svarer til " + string.Join(" + ", lines.Select(l => RoleName(l.Role)).ToList()) + ".";
            return new MembershipSplit(lines, [], false, text);
        }

        if (combinations.Count > 1)
        {
            return new MembershipSplit([], [new MembershipReview(ReviewType.AmbiguousSplit, null, amount,
                    "Beløbet kan opdeles på flere måder (fx porto eller rykker). Vælg fordeling manuelt.")],
                true, "Tvetydig fordeling af kontingent.");
        }

        if (amount % fee == 0m)
        {
            return new MembershipSplit([], [new MembershipReview(ReviewType.PossibleDuplicatePayment, fee, amount,
                    $"Beløbet svarer til {amount / fee:N0} gange kontingentet. Mulig dobbeltbetaling eller betaling for flere år.")],
                true, "Mulig dobbeltbetaling – kræver manuel vurdering.");
        }

        return new MembershipSplit([], [new MembershipReview(ReviewType.PossibleOverpayment, fee, amount,
                $"Overbetaling på {amount - fee:N2} kr. svarer ikke til kendte gebyrer. Vælg fordeling manuelt.")],
            true, "Ukendt overbetaling – kræver manuel gennemgang.");
    }

    /// <summary>True when the amount equals or is below a known membership combination (used for pattern guessing).</summary>
    public static bool IsKnownCombination(decimal amount, AccountingYearSettings settings) =>
        Combinations(settings).Any(c => c.Total == amount);

    private static IEnumerable<(decimal Total, MembershipLine[] Lines)> Combinations(AccountingYearSettings s)
    {
        foreach (var postage in new[] { 0m, s.PostageFee }.Distinct())
        {
            foreach (var reminder in new[] { 0m, s.ReminderFee }.Distinct())
            {
                yield return (s.MembershipFee + postage + reminder,
                [
                    new MembershipLine(CategoryRole.MembershipFee, s.MembershipFee),
                    new MembershipLine(CategoryRole.Postage, postage),
                    new MembershipLine(CategoryRole.ReminderFee, reminder)
                ]);
            }
        }
    }

    private static string RoleName(CategoryRole role) => role switch
    {
        CategoryRole.MembershipFee => "kontingent",
        CategoryRole.Postage => "porto",
        CategoryRole.ReminderFee => "rykkergebyr",
        _ => role.ToString()
    };
}
