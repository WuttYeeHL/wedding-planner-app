using Microsoft.EntityFrameworkCore;
using WeddingPlanner.Application.Events;
using WeddingPlanner.Domain.Events;
using WeddingPlanner.Domain.Weddings;

namespace WeddingPlanner.Infrastructure.Persistence.Repositories;

/// <summary>
/// EF Core implementation of <see cref="IEventRepository"/>. The membership filter runs in SQL
/// as an EXISTS subquery on WeddingMembers, because WeddingEvent has no navigation to its wedding.
/// </summary>
public sealed class EventRepository(AppDbContext db) : IEventRepository
{
    public void Add(WeddingEvent weddingEvent) => db.Events.Add(weddingEvent);

    // Tracked (no AsNoTracking): update and delete load the event with this and then change or remove it.
    public Task<WeddingEvent?> GetForMemberAsync(
        Guid weddingId, Guid eventId, Guid userId, CancellationToken cancellationToken) =>
        ForMember(weddingId, userId)
            .Where(e => e.Id == eventId)
            .SingleOrDefaultAsync(cancellationToken);

    // Read-only, so not tracked: EF skips the change-tracking work.
    public async Task<IReadOnlyList<WeddingEvent>> ListForMemberAsync(
        Guid weddingId, Guid userId, CancellationToken cancellationToken) =>
        await ForMember(weddingId, userId)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

    public void Remove(WeddingEvent weddingEvent) => db.Events.Remove(weddingEvent);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);

    // The wedding's events, only if the user is a member of that wedding. Shared so every read applies the filter.
    private IQueryable<WeddingEvent> ForMember(Guid weddingId, Guid userId) =>
        db.Events.Where(e =>
            e.WeddingId == weddingId
            && db.Set<WeddingMember>().Any(m => m.WeddingId == e.WeddingId && m.UserId == userId));
}
