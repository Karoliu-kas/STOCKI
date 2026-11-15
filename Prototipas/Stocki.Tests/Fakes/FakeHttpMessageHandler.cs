using System.Net;
using System.Text;

namespace Stocki.Tests.Fakes;

/// <summary>
/// Pakeičia tikrą HTTP ryšį: grąžina nurodytą atsakymą ir įsimena gautą užklausą.
/// </summary>
internal sealed class FakeHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
{
    public HttpRequestMessage? LastRequest { get; private set; }

    public string? LastRequestBody { get; private set; }

    public static FakeHttpMessageHandler RespondingWith(HttpStatusCode statusCode, string body = "") =>
        new(_ => new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        });

    public static FakeHttpMessageHandler Throwing(Exception exception) =>
        new(_ => throw exception);

    public HttpClient CreateClient(string baseAddress) => new(this) { BaseAddress = new Uri(baseAddress) };

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        LastRequest = request;
        LastRequestBody = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);

        return respond(request);
    }
}
