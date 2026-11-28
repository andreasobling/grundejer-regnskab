using AssociationAccounting.Domain.Membership;

namespace AssociationAccounting.Domain.Categorization;

public sealed record SuggestedLine(int CategoryId, decimal Amount);

public sealed record CategorizationSuggestion(
    IReadOnlyList<SuggestedLine> Lines,
    IReadOnlyList<MembershipReview> Reviews,
    ConfidenceLevel Confidence,
    string Reason)
{
    public static CategorizationSuggestion None(string reason) => new([], [], ConfidenceLevel.Unknown, reason);

    public bool HasLines => Lines.Count > 0;

    /// <summary>Automatic suggestions are never "approved". Low/unknown or flagged suggestions need review.</summary>
    public CategorizationStatus Status =>
        !HasLines || Confidence <= ConfidenceLevel.Low || Reviews.Any(r => r.Type != ReviewType.PossibleUnderpayment)
            ? CategorizationStatus.NeedsReview
            : CategorizationStatus.AutoSuggested;
}

/// <summary>A previously categorized (approved) transaction used for historical matching.</summary>
public sealed record HistoricalTransaction(int Year, string Description, decimal Amount, IReadOnlyList<SuggestedLine> Allocations);

public sealed record CategorizationInput(string Description, decimal Amount);

public sealed class CategorizationContext
{
    public required AccountingYearSettings? Settings { get; init; }
    public required IReadOnlyList<AccountingCategory> Categories { get; init; }
    public IReadOnlyList<CategorizationRule> Rules { get; init; } = [];
    public IReadOnlyList<HistoricalTransaction> History { get; init; } = [];

    public int? CategoryIdFor(CategoryRole role) =>
        Categories.FirstOrDefault(c => c.Role == role && c.IsActive)?.Id;

    public bool IsMembershipCategory(int categoryId) =>
        Categories.Any(c => c.Id == categoryId && c.Role is CategoryRole.MembershipFee or CategoryRole.Postage or CategoryRole.ReminderFee);

    /// <summary>Applies the membership splitter and maps roles to category ids.</summary>
    public CategorizationSuggestion MembershipSuggestion(decimal amount, ConfidenceLevel confidence, string source)
    {
        if (Settings is null)
        {
            return CategorizationSuggestion.None("Ingen kontingentsatser for året.");
        }

        var split = MembershipFeeSplitter.Split(amount, Settings);
        var lines = new List<SuggestedLine>();
        foreach (var line in split.Lines)
        {
            var id = CategoryIdFor(line.Role);
            if (id is null)
            {
                return new CategorizationSuggestion([], split.Reviews, ConfidenceLevel.Low,
                    $"{source} Mangler kategori med rollen {line.Role}.");
            }

            lines.Add(new SuggestedLine(id.Value, line.Amount));
        }

        var effective = split.RequiresManualReview ? ConfidenceLevel.Low : confidence;
        return new CategorizationSuggestion(lines, split.Reviews, effective, $"{source} {split.Explanation}");
    }
}

/// <summary>One level of the categorization engine. Returns null when it has no opinion.</summary>
public interface ICategorizationStrategy
{
    CategorizationSuggestion? Suggest(CategorizationInput input, CategorizationContext context);
}
