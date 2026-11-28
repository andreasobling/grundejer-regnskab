using System.Globalization;
using System.Text;

namespace AssociationAccounting.Domain;

/// <summary>
/// Normalizes bank texts for matching. Handles the legacy bank's broken Danish characters
/// (e.g. "Tj»rnen" = "Tjørnen", "Bromb{rhegnet" = "Brombærhegnet", "Niv}" = "Nivå").
/// </summary>
public static class TextNormalizer
{
    public static string Normalize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return "";
        }

        var sb = new StringBuilder(text.Length);
        foreach (var ch in text.ToLower(CultureInfo.GetCultureInfo("da-DK")))
        {
            sb.Append(ch switch
            {
                '»' or 'ø' => 'o',
                '{' or 'æ' => 'a',
                '}' or 'å' => 'a',
                _ when char.IsLetterOrDigit(ch) => ch,
                _ => ' '
            });
        }

        return string.Join(' ', sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    /// <summary>Normalized text without digits, used for "same counterparty" matching across years.</summary>
    public static string Key(string? text) =>
        string.Join(' ', Normalize(text)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(t => !t.Any(char.IsDigit)));
}
