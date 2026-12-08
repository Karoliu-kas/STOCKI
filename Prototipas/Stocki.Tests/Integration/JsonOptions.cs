using System.Text.Json;
using System.Text.Json.Serialization;

namespace Stocki.Tests.Integration;

/// <summary>
/// API grąžina enum reikšmes tekstu ("Admin", "Positive"), todėl testams reikia to paties keitiklio.
/// </summary>
internal static class JsonOptions
{
    public static readonly JsonSerializerOptions Default = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };
}
