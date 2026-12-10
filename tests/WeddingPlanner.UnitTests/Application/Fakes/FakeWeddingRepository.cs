using WeddingPlanner.Application.Weddings;
using WeddingPlanner.Domain.Weddings;

namespace WeddingPlanner.UnitTests.Application.Fakes;

/// <summary>In-memory repository that applies the same membership filter as the real one.</summary>
internal sealed class FakeWeddingRepository : IWeddingRepository
{
    public List<Wedding> Weddings { get; } = [];

    public int SaveCount { get; private set; }

    public void Add(Wedding wedding) => Weddings.Add(wedding);

    public Task<Wedding?> GetForMemberAsync(Guid weddingId, Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult(Weddings.SingleOrDefault(w => w.Id == weddingId && IsMember(w, userId)));

    public Task<IReadOnlyList<Wedding>> ListForMemberAsync(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Wedding>>(Weddings.Where(w => IsMember(w, userId)).ToList());

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        SaveCount++;
        return Task.CompletedTask;
    }

    /// <summary>Whether the user is a member of the wedding with this id; used by other fakes for their membership filter.</summary>
    public bool IsMember(Guid weddingId, Guid userId) =>
        Weddings.Any(w => w.Id == weddingId && IsMember(w, userId));

    private static bool IsMember(Wedding wedding, Guid userId) => wedding.Members.Any(m => m.UserId == userId);
}
