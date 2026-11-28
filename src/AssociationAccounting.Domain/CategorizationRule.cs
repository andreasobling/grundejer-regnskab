namespace AssociationAccounting.Domain;

/// <summary>
/// Rule for automatic categorization. Matches when the bank description contains <see cref="MatchText"/>
/// (case-insensitive) and optional amount criteria are met.
/// </summary>
public class CategorizationRule
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string MatchText { get; set; } = "";

    /// <summary>When set, the bank amount must equal this value.</summary>
    public decimal? MatchAmount { get; set; }

    /// <summary>When set, only incoming (true) or outgoing (false) transactions match.</summary>
    public bool? IncomingOnly { get; set; }

    /// <summary>When true, the payment is split using the year's membership fee rates instead of <see cref="Lines"/>.</summary>
    public bool IsMembershipPayment { get; set; }

    /// <summary>Higher priority wins when several rules match.</summary>
    public int Priority { get; set; }

    public bool IsActive { get; set; } = true;

    public List<CategorizationRuleLine> Lines { get; set; } = [];

    public bool Matches(string description, decimal amount)
    {
        if (!IsActive || string.IsNullOrWhiteSpace(MatchText))
        {
            return false;
        }

        if (IncomingOnly is bool incoming && incoming != amount > 0)
        {
            return false;
        }

        if (MatchAmount is decimal expected && expected != amount)
        {
            return false;
        }

        return TextNormalizer.Normalize(description).Contains(TextNormalizer.Normalize(MatchText), StringComparison.Ordinal);
    }
}

/// <summary>
/// One target category of a rule. A line with <see cref="FixedAmount"/> null receives the remainder.
/// Fixed amounts are given as positive numbers and get the sign of the bank transaction.
/// </summary>
public class CategorizationRuleLine
{
    public int Id { get; set; }
    public int CategorizationRuleId { get; set; }
    public int AccountingCategoryId { get; set; }
    public decimal? FixedAmount { get; set; }
}
