namespace AssociationAccounting.Domain.Categorization;

/// <summary>Level 1: stored rules. Highest priority, then longest match text wins.</summary>
public sealed class RuleStrategy : ICategorizationStrategy
{
    public CategorizationSuggestion? Suggest(CategorizationInput input, CategorizationContext context)
    {
        var rule = context.Rules
            .Where(r => r.Matches(input.Description, input.Amount))
            .OrderByDescending(r => r.Priority)
            .ThenByDescending(r => r.MatchAmount.HasValue)
            .ThenByDescending(r => r.MatchText.Length)
            .FirstOrDefault();

        if (rule is null)
        {
            return null;
        }

        var source = $"Matcher reglen \"{rule.Name}\".";
        if (rule.IsMembershipPayment)
        {
            return context.MembershipSuggestion(input.Amount, ConfidenceLevel.High, source);
        }

        if (rule.Lines.Count == 0)
        {
            return null;
        }

        var sign = Math.Sign(input.Amount);
        var lines = new List<SuggestedLine>();
        foreach (var line in rule.Lines.Where(l => l.FixedAmount.HasValue))
        {
            lines.Add(new SuggestedLine(line.AccountingCategoryId, sign * line.FixedAmount!.Value));
        }

        var remainderLine = rule.Lines.FirstOrDefault(l => !l.FixedAmount.HasValue);
        var remainder = input.Amount - lines.Sum(l => l.Amount);
        if (remainderLine is not null)
        {
            lines.Add(new SuggestedLine(remainderLine.AccountingCategoryId, remainder));
        }
        else if (remainder != 0m)
        {
            return new CategorizationSuggestion(lines, [], ConfidenceLevel.Low,
                $"{source} Reglens faste beløb passer ikke med posteringen (difference {remainder:N2}).");
        }

        return new CategorizationSuggestion(lines.Where(l => l.Amount != 0m).ToList(), [], ConfidenceLevel.High, source);
    }
}

/// <summary>Level 2: approved transactions from earlier years with the same counterparty text.</summary>
public sealed class HistoryStrategy : ICategorizationStrategy
{
    public CategorizationSuggestion? Suggest(CategorizationInput input, CategorizationContext context)
    {
        var key = TextNormalizer.Key(input.Description);
        if (key.Length < 3)
        {
            return null;
        }

        var matches = context.History
            .Where(h => Math.Sign(h.Amount) == Math.Sign(input.Amount) && TextNormalizer.Key(h.Description) == key)
            .OrderByDescending(h => h.Year)
            .ToList();

        if (matches.Count == 0)
        {
            return null;
        }

        var latest = matches[0];
        if (latest.Allocations.All(a => context.IsMembershipCategory(a.CategoryId)) && input.Amount > 0)
        {
            return context.MembershipSuggestion(input.Amount, ConfidenceLevel.Medium,
                $"Samme afsender som kontingentbetaling i {latest.Year}.");
        }

        var categories = latest.Allocations.Select(a => a.CategoryId).Distinct().ToList();
        if (categories.Count != 1)
        {
            return new CategorizationSuggestion([], [], ConfidenceLevel.Low,
                $"Lignende postering i {latest.Year} var fordelt på flere kategorier – fordel manuelt.");
        }

        var consistent = matches.All(m => m.Allocations.All(a => a.CategoryId == categories[0]));
        var confidence = consistent && matches.Count > 1 ? ConfidenceLevel.High : ConfidenceLevel.Medium;
        return new CategorizationSuggestion([new SuggestedLine(categories[0], input.Amount)], [], confidence,
            $"Matcher {matches.Count} tidligere postering(er) med samme tekst (senest {latest.Year}).");
    }
}

/// <summary>
/// Level 3: weak guess from amount + text. An amount alone is never enough for more than low confidence.
/// </summary>
public sealed class PatternStrategy : ICategorizationStrategy
{
    private static readonly string[] MembershipHints = ["kontingent", "faktura", "fak", "fakt", "tjornen", "rormosen", "brombarhegnet"];

    public CategorizationSuggestion? Suggest(CategorizationInput input, CategorizationContext context)
    {
        if (input.Amount <= 0 || context.Settings is null)
        {
            return null;
        }

        var normalized = TextNormalizer.Normalize(input.Description);
        var hasHint = MembershipHints.Any(h => normalized.Split(' ').Any(w => w.StartsWith(h, StringComparison.Ordinal)));
        var amountFits = Membership.MembershipFeeSplitter.IsKnownCombination(input.Amount, context.Settings)
                         || input.Amount < context.Settings.MembershipFee;

        if (!hasHint && !amountFits)
        {
            return null;
        }

        var confidence = hasHint && amountFits ? ConfidenceLevel.Medium : ConfidenceLevel.Low;
        var reason = hasHint ? "Teksten ligner en kontingentbetaling." : "Beløbet passer med kontingentsatserne, men teksten bekræfter det ikke.";
        return context.MembershipSuggestion(input.Amount, confidence, reason);
    }
}

/// <summary>Runs the strategies in priority order and returns the first opinion.</summary>
public sealed class CategorizationEngine(IEnumerable<ICategorizationStrategy> strategies)
{
    private readonly IReadOnlyList<ICategorizationStrategy> _strategies = strategies.ToList();

    public static CategorizationEngine CreateDefault() =>
        new([new RuleStrategy(), new HistoryStrategy(), new PatternStrategy()]);

    public CategorizationSuggestion Suggest(CategorizationInput input, CategorizationContext context)
    {
        foreach (var strategy in _strategies)
        {
            var suggestion = strategy.Suggest(input, context);
            if (suggestion is not null)
            {
                return suggestion;
            }
        }

        return new CategorizationSuggestion([], [new Membership.MembershipReview(ReviewType.UnknownPayment, null, input.Amount,
            "Ingen regel eller historik matcher posteringen.")], ConfidenceLevel.Unknown, "Ukendt postering – kræver manuel kategorisering.");
    }
}
