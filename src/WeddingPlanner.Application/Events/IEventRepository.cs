using WeddingPlanner.Domain.Events;

namespace WeddingPlanner.Application.Events;

/// <summary>
/// Stores and loads events. Implemented in Infrastructure with EF Core.
/// Reads take the user's id and only return events of weddings that user is a member of,
/// so a caller cannot forget the membership check (same approach as IWeddingRepository).
/// </summary>
public interface IEventRepository
{
    /// <summary>Starts tracking a new event; it is written to the database by <see cref="SaveChangesAsync"/>.</summary>
    void Add(WeddingEvent weddingEvent);

    /// <summary>
    /// The event, or null if it does not exist, belongs to a different wedding, or the user is not a member.
    /// Tracked, so changes to it are saved by <see cref="SaveChangesAsync"/>.
    /// </summary>
    Task<WeddingEvent?> GetForMemberAsync(Guid weddingId, Guid eventId, Guid userId, CancellationToken cancellationToken);

    /// <summary>The wedding's events, or an empty list if the user is not a member. Not sorted.</summary>
    Task<IReadOnlyList<WeddingEvent>> ListForMemberAsync(Guid weddingId, Guid userId, CancellationToken cancellationToken);

    /// <summary>Marks the event for deletion; it is removed from the database by <see cref="SaveChangesAsync"/>.</summary>
    void Remove(WeddingEvent weddingEvent);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
