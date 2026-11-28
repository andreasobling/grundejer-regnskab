using System.Globalization;
using AssociationAccounting.Domain;

namespace AssociationAccounting.Application.Import;

public enum PreviewRowState
{
    Valid,
    Invalid,
    WrongYear,
    PossibleDuplicate
}

public sealed record ParsedBankRow(
    int RowNumber,
    DateOnly? Date,
    string Description,
    string? ExtraText,
    decimal? Amount,
    decimal? Balance,
    PreviewRowState State,
    string? Message)
{
    /// <summary>Whether the row is selected for import. Possible duplicates default to not selected.</summary>
    public bool Include { get; set; } = State is PreviewRowState.Valid;
}

public sealed record ImportPreview(int AccountingYearId, int Year, string FileName, IReadOnlyList<ParsedBankRow> Rows, IReadOnlyList<string> FileErrors)
{
    public bool CanImport => FileErrors.Count == 0 && Rows.Any(r => r.Include);
    public int ValidCount => Rows.Count(r => r.State == PreviewRowState.Valid);
    public int InvalidCount => Rows.Count(r => r.State is PreviewRowState.Invalid or PreviewRowState.WrongYear);
    public int DuplicateCount => Rows.Count(r => r.State == PreviewRowState.PossibleDuplicate);
}

/// <summary>Key used to detect probable duplicates (the bank provides no stable transaction id).</summary>
public sealed record DuplicateKey(DateOnly Date, decimal Amount, string Text, decimal? Balance)
{
    public static DuplicateKey From(DateOnly date, decimal amount, string description, decimal? balance) =>
        new(date, amount, TextNormalizer.Normalize(description), balance);
}

/// <summary>
/// Validates raw rows and flags duplicates. Duplicate detection uses date + amount + text + running balance.
/// Since the running balance changes after every movement, two genuine identical payments on the same day
/// get different balances and are not flagged. Without balances, identical rows are counted so an equal number
/// of existing rows is required before a row is flagged.
/// </summary>
public static class BankRowValidator
{
    private static readonly CultureInfo Danish = CultureInfo.GetCultureInfo("da-DK");

    public static IReadOnlyList<ParsedBankRow> Validate(IReadOnlyList<RawBankRow> rows, int year, IEnumerable<DuplicateKey> existing)
    {
        var existingCounts = existing.GroupBy(k => k).ToDictionary(g => g.Key, g => g.Count());
        var result = new List<ParsedBankRow>(rows.Count);

        foreach (var raw in rows)
        {
            var errors = new List<string>();
            var date = ParseDate(raw.Date);
            if (date is null) errors.Add($"Ugyldig dato '{raw.Date}'");

            var amount = ParseDecimal(raw.Amount);
            if (amount is null) errors.Add($"Ugyldigt beløb '{raw.Amount}'");

            var balance = raw.Balance is null || raw.Balance is string { Length: 0 } ? null : ParseDecimal(raw.Balance);
            if (raw.Balance is not null && raw.Balance is not string { Length: 0 } && balance is null)
                errors.Add($"Ugyldig saldo '{raw.Balance}'");

            var description = Convert.ToString(raw.Text, Danish)?.Trim() ?? "";
            if (description.Length == 0) errors.Add("Tekst mangler");

            var currency = Convert.ToString(raw.Currency, Danish)?.Trim();
            if (!string.IsNullOrEmpty(currency) && !string.Equals(currency, "DKK", StringComparison.OrdinalIgnoreCase))
                errors.Add($"Valuta '{currency}' understøttes ikke (kun DKK)");

            var extra = Convert.ToString(raw.ExtraText, Danish)?.Trim();
            if (string.IsNullOrEmpty(extra)) extra = null;

            PreviewRowState state;
            string? message = null;
            if (errors.Count > 0)
            {
                state = PreviewRowState.Invalid;
                message = string.Join("; ", errors);
            }
            else if (date!.Value.Year != year)
            {
                state = PreviewRowState.WrongYear;
                message = $"Datoen hører ikke til regnskabsåret {year}";
            }
            else
            {
                var key = DuplicateKey.From(date.Value, amount!.Value, description, balance);
                if (existingCounts.TryGetValue(key, out var count) && count > 0)
                {
                    existingCounts[key] = count - 1;
                    state = PreviewRowState.PossibleDuplicate;
                    message = "Mulig dublet – en tilsvarende postering findes allerede";
                }
                else
                {
                    state = PreviewRowState.Valid;
                }
            }

            result.Add(new ParsedBankRow(raw.RowNumber, date, description, extra, amount, balance, state, message));
        }

        return result;
    }

    public static DateOnly? ParseDate(object? value) => value switch
    {
        DateTime dt => DateOnly.FromDateTime(dt),
        DateOnly d => d,
        double oa when oa > 0 && oa < 2958466 => DateOnly.FromDateTime(DateTime.FromOADate(oa)),
        string s when DateOnly.TryParseExact(s.Trim(), ["dd-MM-yyyy", "dd.MM.yyyy", "d-M-yyyy", "d.M.yyyy", "yyyy-MM-dd", "dd/MM/yyyy"],
            Danish, DateTimeStyles.None, out var d) => d,
        string s when DateTime.TryParse(s.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dt) && s.Contains('T') => DateOnly.FromDateTime(dt),
        _ => null
    };

    public static decimal? ParseDecimal(object? value) => value switch
    {
        decimal d => d,
        double d => Math.Round((decimal)d, 2),
        int i => i,
        long l => l,
        string s when decimal.TryParse(s.Trim(), NumberStyles.Number, Danish, out var d) => d,
        string s when decimal.TryParse(s.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var d) => d,
        _ => null
    };
}
