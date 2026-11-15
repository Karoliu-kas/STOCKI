using Stocki.Core.Interfaces;
using Stocki.Core.Models;

namespace Stocki.Tests.Fakes;

internal sealed class FakeNewsSource : INewsSource
{
    public List<NewsItem> Items { get; } = [];

    public Exception? ExceptionToThrow { get; set; }

    public int CallCount { get; private set; }

    public DateTime? LastPublishedAfter { get; private set; }

    public Task<IReadOnlyList<NewsItem>> GetLatestAsync(
        string query,
        DateTime? publishedAfter,
        CancellationToken cancellationToken = default)
    {
        CallCount++;
        LastPublishedAfter = publishedAfter;

        if (ExceptionToThrow is not null)
        {
            throw ExceptionToThrow;
        }

        return Task.FromResult<IReadOnlyList<NewsItem>>(Items);
    }
}
