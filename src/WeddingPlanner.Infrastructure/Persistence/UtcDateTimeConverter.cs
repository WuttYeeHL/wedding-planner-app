using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace WeddingPlanner.Infrastructure.Persistence;

/// <summary>
/// Writes DateTime values unchanged (they are already UTC; the domain checks this) and marks values read
/// from the database as <see cref="DateTimeKind.Utc"/>. The stored value never changes, only its label.
/// </summary>
public sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    toDatabase => toDatabase,
    fromDatabase => DateTime.SpecifyKind(fromDatabase, DateTimeKind.Utc));
