using Stocki.Core.Interfaces;

namespace Stocki.Tests.Fakes;

/// <summary>
/// Grąžina iš anksto nurodytus atsakymus iš eilės. Paskutinis atsakymas kartojamas.
/// </summary>
internal sealed class FakeLanguageModelClient(params Func<string>[] responses) : ILanguageModelClient
{
    public int CallCount { get; private set; }

    public static Func<string> Returns(string response) => () => response;

    public static Func<string> Throws(Exception exception) => () => throw exception;

    public Task<string> GenerateJsonAsync(string prompt, CancellationToken cancellationToken = default)
    {
        var response = responses[Math.Min(CallCount, responses.Length - 1)];
        CallCount++;

        return Task.FromResult(response());
    }
}
