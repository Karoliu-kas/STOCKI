using Stocki.Core.Analysis;
using Stocki.Core.Models;

namespace Stocki.Tests.Core;

public sealed class SummaryNumberCheckerTests
{
    private static readonly NewsItem Item = new(
        Title: "Apple shares rise 3.5% after third quarter results",
        Description: "Apple reported revenue of $94.9 billion, up 6% from a year ago, and 1,200 new stores were mentioned.",
        Content: "The company said three new products will launch in 2026, with 20% higher margins.",
        Url: "https://news.com/apple",
        SourceName: "Reuters",
        PublishedAt: DateTime.UtcNow);

    [Theory]
    [InlineData("Apple akcijos pakilo 3,5 % po ketvirčio rezultatų.")]      // lietuviškas kablelis
    [InlineData("Apple akcijos pakilo 3.5 %.")]                              // taškas
    [InlineData("Pajamos siekė 94,9 mlrd. JAV dolerių ir augo 6 %.")]
    [InlineData("Paminėta 1 200 naujų parduotuvių.")]                         // tūkstančiai su tarpu
    [InlineData("Paminėta 1200 naujų parduotuvių.")]                          // tūkstančiai be skyriklio
    [InlineData("2026 m. pasirodys 3 nauji produktai, marža didesnė 20 %.")] // "three" -> 3
    [InlineData("Trečiojo ketvirčio (3 ketv.) rezultatai buvo geri.")]        // "third" -> 3
    [InlineData("Santrauka be jokių skaičių.")]
    public void FindUnsupportedNumbers_NumbersPresentInArticle_ReturnsEmpty(string summary)
    {
        Assert.Empty(SummaryNumberChecker.FindUnsupportedNumbers(summary, Item));
    }

    [Theory]
    [InlineData("Apple akcijos pakilo 15 %.", "15")]
    [InlineData("Apple akcijos pakilo 4,5 %.", "4,5")]
    [InlineData("Pajamos siekė 2 mlrd. JAV dolerių.", "2")]
    [InlineData("Marža padidėjo 20 %, o pelnas – 35 %.", "35")]
    [InlineData("Produktai pasirodys 2027 m.", "2027")]
    public void FindUnsupportedNumbers_InventedNumber_ReturnsIt(string summary, string expectedNumber)
    {
        var unsupported = SummaryNumberChecker.FindUnsupportedNumbers(summary, Item);

        Assert.Equal([expectedNumber], unsupported);
    }

    [Fact]
    public void IsSupported_InventedNumber_ReturnsFalse()
    {
        Assert.False(SummaryNumberChecker.IsSupported("Akcijos pakilo 50 %.", Item));
    }
}
