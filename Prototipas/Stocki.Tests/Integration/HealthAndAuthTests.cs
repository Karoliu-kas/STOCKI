using System.Net;

namespace Stocki.Tests.Integration;

public sealed class HealthAndAuthTests : IDisposable
{
    private readonly StockiApiFactory _factory = new();

    [Fact]
    public async Task Health_WithoutLogin_Returns200Healthy()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("/api/feed")]
    [InlineData("/api/companies")]
    [InlineData("/api/organization/settings")]
    public async Task ProtectedEndpoint_WithoutLogin_Returns401(string path)
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_WrongPassword_Returns401WithLithuanianMessage()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsync("/api/auth/login", JsonContent("""{"username": "vu-admin", "password": "neteisingas"}"""));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains("Neteisingas vartotojo vardas arba slaptažodis.", await response.Content.ReadAsStringAsync());
    }

    private static StringContent JsonContent(string json) =>
        new(json, System.Text.Encoding.UTF8, "application/json");

    public void Dispose() => _factory.Dispose();
}
