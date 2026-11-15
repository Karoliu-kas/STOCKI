using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Stocki.Services.Data;

internal sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    value => value.ToUniversalTime(),
    value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
