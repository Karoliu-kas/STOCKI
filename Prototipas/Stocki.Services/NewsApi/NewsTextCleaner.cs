using System.Net;
using System.Text.RegularExpressions;

namespace Stocki.Services.NewsApi;

/// <summary>
/// Išvalo NewsAPI tekstą: pašalina HTML žymes, "[+1234 chars]" priedą ir perteklinius tarpus.
/// </summary>
internal static partial class NewsTextCleaner
{
    public static string? Clean(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var cleaned = HtmlTagRegex().Replace(text, " ");
        cleaned = TruncationMarkerRegex().Replace(cleaned, string.Empty);
        cleaned = WebUtility.HtmlDecode(cleaned);
        cleaned = WhitespaceRegex().Replace(cleaned, " ").Trim();

        return cleaned.Length > 0 ? cleaned : null;
    }

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex HtmlTagRegex();

    [GeneratedRegex(@"\s*\[\+\d+ chars\]\s*$")]
    private static partial Regex TruncationMarkerRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}
