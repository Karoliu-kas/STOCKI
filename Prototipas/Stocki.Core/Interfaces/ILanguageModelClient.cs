using Stocki.Core.Exceptions;

namespace Stocki.Core.Interfaces;

public interface ILanguageModelClient
{
    Task<string> GenerateJsonAsync(string prompt, CancellationToken cancellationToken = default);
}
