namespace Stocki.Core.Exceptions;

public enum NewsSourceError
{
    Unavailable,
    RateLimited
}

public sealed class NewsSourceException(NewsSourceError error, string message, Exception? innerException = null)
    : Exception(message, innerException)
{
    public NewsSourceError Error { get; } = error;
}
