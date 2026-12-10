using WeddingPlanner.Application.Events;
using WeddingPlanner.Domain.Events;

namespace WeddingPlanner.UnitTests.Application.Fakes;

/// <summary>
/// In-memory repository that applies the same filters as the real one: the event must belong to the given wedding,
/// and the user must be a member of it (checked against the weddings in <paramref name="weddings"/>).
/// </summary>
internal sealed class FakeEventRepository(FakeWeddingRepository weddings) : IEventRepository
{
    public List<WeddingEvent> Events { get; } = [];

    public int SaveCount { get; private set; }

    public void Add(WeddingEvent weddingEvent) => Events.Add(weddingEvent);

    public Task<WeddingEvent?> GetForMemberAsync(
        Guid weddingId, Guid eventId, Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult(Events.SingleOrDefault(e =>
            e.Id == eventId && e.WeddingId == weddingId && weddings.IsMember(weddingId, userId)));

    public Task<IReadOnlyList<WeddingEvent>> ListForMemberAsync(
        Guid weddingId, Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<WeddingEvent>>(
            Events.Where(e => e.WeddingId == weddingId && weddings.IsMember(weddingId, userId)).ToList());

    public void Remove(WeddingEvent weddingEvent) => Events.Remove(weddingEvent);

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        SaveCount++;
        return Task.CompletedTask;
    }
}
