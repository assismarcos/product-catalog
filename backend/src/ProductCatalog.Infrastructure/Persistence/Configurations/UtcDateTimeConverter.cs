using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ProductCatalog.Infrastructure.Persistence.Configurations;

// Timestamps are UTC DateTimeOffset in C# and datetime2(0) in SQL (DD-01 §4): no offset column needed.
public sealed class UtcDateTimeConverter() : ValueConverter<DateTimeOffset, DateTime>(
    value => value.UtcDateTime,
    value => new DateTimeOffset(DateTime.SpecifyKind(value, DateTimeKind.Utc)));
