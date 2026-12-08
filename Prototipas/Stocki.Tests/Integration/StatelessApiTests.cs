using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Stocki.Api.Contracts;
using Stocki.Services.Data;

namespace Stocki.Tests.Integration;

/// <summary>
/// Įrodo, kad API nelaiko naudotojo būsenos proceso atmintyje: slapukas, gautas iš vieno serverio proceso,
/// galioja visai naujam procesui, jei šis naudoja tą pačią DB ir tuos pačius Data Protection raktus.
/// </summary>
public sealed class StatelessApiTests : IDisposable
{
    private const string CookieName = "Stocki.Auth";

    private readonly string _sharedDirectory = StockiApiFactory.CreateTemporaryDirectory();

    [Fact]
    public async Task AuthCookie_FromFirstInstance_WorksOnNewInstanceWithSameKeysAndDatabase()
    {
        string cookie;
        using (var firstInstance = new StockiApiFactory(_sharedDirectory))
        {
            cookie = await LoginAndGetCookieAsync(firstInstance, SeedData.KaunasViewer);
        } // pirmasis "serveris" sustabdytas – jo atmintis dingo

        using var secondInstance = new StockiApiFactory(_sharedDirectory);
        var client = secondInstance.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

        var meResponse = await SendWithCookieAsync(client, "/api/auth/me", cookie);
        var feedResponse = await SendWithCookieAsync(client, "/api/feed", cookie);

        Assert.Equal(HttpStatusCode.OK, meResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, feedResponse.StatusCode);
        var me = await meResponse.Content.ReadFromJsonAsync<UserResponse>(JsonOptions.Default);
        Assert.Equal(SeedData.KaunasOrganizationId, me!.OrganizationId);
    }

    [Fact]
    public async Task AuthCookie_OnInstanceWithDifferentKeys_IsRejected()
    {
        // Kontrolinis atvejis: be bendrų raktų slapuko iššifruoti neįmanoma, todėl 401
        string cookie;
        using (var firstInstance = new StockiApiFactory(_sharedDirectory))
        {
            cookie = await LoginAndGetCookieAsync(firstInstance, SeedData.KaunasViewer);
        }

        using var otherInstance = new StockiApiFactory();
        var client = otherInstance.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

        var response = await SendWithCookieAsync(client, "/api/feed", cookie);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static async Task<string> LoginAndGetCookieAsync(StockiApiFactory factory, string username)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        var response = await client.PostAsJsonAsync("/api/auth/login", new { username, password = SeedData.DemoPassword });
        response.EnsureSuccessStatusCode();

        // "Stocki.Auth=<užšifruoti claims>; path=/; ..." -> paliekama tik "Stocki.Auth=<...>"
        var setCookie = response.Headers.GetValues("Set-Cookie").Single(value => value.StartsWith(CookieName + "="));
        return setCookie.Split(';')[0];
    }

    private static Task<HttpResponseMessage> SendWithCookieAsync(HttpClient client, string path, string cookie)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add("Cookie", cookie);
        return client.SendAsync(request);
    }

    public void Dispose() => StockiApiFactory.DeleteDirectory(_sharedDirectory);
}
