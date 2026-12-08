using System.Globalization;
using System.Text.RegularExpressions;
using Stocki.Core.Models;

namespace Stocki.Core.Analysis;

/// <summary>
/// Haliucinacijų filtras: AI santraukoje esantys skaičiai (15, 3.5, 20 %, 2 mlrd.) turi būti ir straipsnio tekste
/// (Title + Description + Content). Jei santraukoje yra skaičius, kurio straipsnyje nėra, laikoma,
/// kad modelis jį išgalvojo, ir analizė atmetama.
/// </summary>
public static partial class SummaryNumberChecker
{
    // Angliški skaičių žodžiai straipsniuose ("three", "third quarter"), kuriuos AI santraukoje gali parašyti skaitmenimis
    private static readonly Dictionary<string, int> NumberWords = new(StringComparer.OrdinalIgnoreCase)
    {
        ["one"] = 1, ["first"] = 1, ["two"] = 2, ["second"] = 2, ["three"] = 3, ["third"] = 3,
        ["four"] = 4, ["fourth"] = 4, ["five"] = 5, ["fifth"] = 5, ["six"] = 6, ["sixth"] = 6,
        ["seven"] = 7, ["seventh"] = 7, ["eight"] = 8, ["eighth"] = 8, ["nine"] = 9, ["ninth"] = 9,
        ["ten"] = 10, ["tenth"] = 10, ["eleven"] = 11, ["twelve"] = 12, ["dozen"] = 12
    };

    /// <summary>
    /// Grąžina santraukos skaičius, kurių nėra straipsnio tekste (tuščias sąrašas – santrauka tinkama).
    /// </summary>
    public static IReadOnlyList<string> FindUnsupportedNumbers(string summary, NewsItem item)
    {
        var sourceText = string.Join(' ', item.Title, item.Description, item.Content);
        var sourceValues = CollectSourceValues(sourceText);

        return NumberRegex().Matches(summary)
            .Select(match => match.Value)
            .Where(number => !ParseCandidates(number).Any(sourceValues.Contains))
            .Distinct()
            .ToList();
    }

    public static bool IsSupported(string summary, NewsItem item) =>
        FindUnsupportedNumbers(summary, item).Count == 0;

    private static HashSet<decimal> CollectSourceValues(string sourceText)
    {
        var values = NumberRegex().Matches(sourceText)
            .SelectMany(match => ParseCandidates(match.Value))
            .ToHashSet();

        foreach (Match word in WordRegex().Matches(sourceText))
        {
            if (NumberWords.TryGetValue(word.Value, out var value))
            {
                values.Add(value);
            }
        }

        return values;
    }

    // Tas pats skaičius gali būti užrašytas skirtingai: "3.5" ir "3,5", "1,200" ir "1 200".
    // Todėl grąžinamos visos galimos skaitinės reikšmės ir lyginamos reikšmės, ne tekstas.
    // Skyriklis laikomas tūkstančių tik prieš lygiai 3 skaitmenų grupes, kad "3.5" netaptų 35.
    private static IEnumerable<decimal> ParseCandidates(string number)
    {
        var compact = number.Replace(" ", "").Replace("\u00A0", "").Replace("\u202F", "");
        var interpretations = new List<string> { compact.Replace(',', '.') }; // 3,5 -> 3.5

        if (EnglishThousandsRegex().IsMatch(compact))
        {
            interpretations.Add(compact.Replace(",", ""));                    // 1,200.5 -> 1200.5
        }

        if (EuropeanThousandsRegex().IsMatch(compact))
        {
            interpretations.Add(compact.Replace(".", "").Replace(',', '.'));  // 1.200,5 -> 1200.5
        }

        foreach (var text in interpretations)
        {
            if (decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value))
            {
                yield return value;
            }
        }
    }

    [GeneratedRegex(@"^\d{1,3}(?:,\d{3})+(?:\.\d+)?$")]
    private static partial Regex EnglishThousandsRegex();

    [GeneratedRegex(@"^\d{1,3}(?:\.\d{3})+(?:,\d+)?$")]
    private static partial Regex EuropeanThousandsRegex();

    // Skaičius su tūkstančių tarpais ("1 200") arba su taškais/kableliais ("1,200.50", "3,5", "20")
    [GeneratedRegex(@"\d{1,3}(?:[ \u00A0\u202F]\d{3})+(?:[.,]\d+)?|\d+(?:[.,]\d+)*")]
    private static partial Regex NumberRegex();

    [GeneratedRegex(@"[A-Za-z]+")]
    private static partial Regex WordRegex();
}
