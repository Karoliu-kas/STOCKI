using System.ComponentModel.DataAnnotations;
using Stocki.Services.NewsApi;

namespace Stocki.Tests.Services;

public sealed class NewsApiOptionsTests
{
    private static bool IsValid(NewsApiOptions options) =>
        Validator.TryValidateObject(options, new ValidationContext(options), [], validateAllProperties: true);

    [Fact]
    public void Validate_RealNewsApiWithoutKey_IsInvalid()
    {
        Assert.False(IsValid(new NewsApiOptions { UseSampleData = false, ApiKey = "" }));
    }

    [Fact]
    public void Validate_RealNewsApiWithKey_IsValid()
    {
        Assert.True(IsValid(new NewsApiOptions { UseSampleData = false, ApiKey = "key" }));
    }

    [Fact]
    public void Validate_SampleDataWithoutKey_IsValid()
    {
        Assert.True(IsValid(new NewsApiOptions { UseSampleData = true, ApiKey = "" }));
    }
}
