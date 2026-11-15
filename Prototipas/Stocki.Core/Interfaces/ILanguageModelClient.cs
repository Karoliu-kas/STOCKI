using Stocki.Core.Exceptions;

namespace Stocki.Core.Interfaces;

public interface ILanguageModelClient
{
    /// <summary>
    /// Nusiunčia užklausą AI modeliui ir grąžina jo atsakymą (tikimasi JSON teksto).
    /// </summary>
    /// <exception cref="LanguageModelException">Kai AI servisas nepasiekiamas arba grąžina tuščią atsakymą.</exception>
    Task<string> GenerateJsonAsync(string prompt, CancellationToken cancellationToken = default);
}
