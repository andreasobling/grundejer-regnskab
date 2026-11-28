namespace AssociationAccounting.Web;

using System.Globalization;
using AssociationAccounting.Domain;

public static class Format
{
    private static readonly CultureInfo Da = CultureInfo.GetCultureInfo("da-DK");

    public static string Amount(decimal value) => value.ToString("N2", Da);

    public static string Amount(decimal? value) => value is null ? "–" : Amount(value.Value);

    public static string Date(DateOnly value) => value.ToString("dd-MM-yyyy", Da);

    public static string Status(CategorizationStatus s) => s switch
    {
        CategorizationStatus.Uncategorized => "Ikke kategoriseret",
        CategorizationStatus.AutoSuggested => "Automatisk foreslået",
        CategorizationStatus.ManuallyApproved => "Godkendt",
        CategorizationStatus.NeedsReview => "Kræver gennemgang",
        _ => s.ToString()
    };

    public static string Confidence(ConfidenceLevel c) => c switch
    {
        ConfidenceLevel.High => "Høj",
        ConfidenceLevel.Medium => "Middel",
        ConfidenceLevel.Low => "Lav",
        _ => "Ukendt"
    };

    public static string Review(ReviewType t) => t switch
    {
        ReviewType.PossibleUnderpayment => "Mulig underbetaling",
        ReviewType.PossibleOverpayment => "Mulig overbetaling",
        ReviewType.PossibleDuplicatePayment => "Mulig dobbeltbetaling",
        ReviewType.UnknownPayment => "Ukendt betaling",
        ReviewType.AmbiguousSplit => "Tvetydig fordeling",
        _ => t.ToString()
    };

    public static string CategoryType(CategoryType t) => t switch
    {
        Domain.CategoryType.Income => "Indtægt",
        Domain.CategoryType.Expense => "Udgift",
        Domain.CategoryType.Liability => "Passiv (balance)",
        _ => t.ToString()
    };

    public static string StatusCss(CategorizationStatus s) => s switch
    {
        CategorizationStatus.ManuallyApproved => "badge ok",
        CategorizationStatus.AutoSuggested => "badge info",
        CategorizationStatus.NeedsReview => "badge warn",
        _ => "badge err"
    };

    public static bool TryParseAmount(string? text, out decimal value) =>
        decimal.TryParse(text, NumberStyles.Number, Da, out value);
}
