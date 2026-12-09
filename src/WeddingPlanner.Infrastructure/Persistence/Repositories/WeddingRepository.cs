using Microsoft.EntityFrameworkCore;
using WeddingPlanner.Application.Weddings;
using WeddingPlanner.Domain.Weddings;

namespace WeddingPlanner.Infrastructure.Persistence.Repositories;

/// <summary>EF Core implementation of <see cref="IWeddingRepository"/>. The membership filter runs in SQL.</summary>
public sealed class WeddingRepository(AppDbContext db) : IWeddingRepository
{
    public void Add(Wedding wedding) => db.Weddings.Add(wedding);

    // Tracked (no AsNoTracking): later use cases (update, invite) will load a wedding with this and change it.
    public Task<Wedding?> GetForMemberAsync(Guid weddingId, Guid userId, CancellationToken cancellationToken) =>
        db.Weddings
            .Include(w => w.Members)
            .Where(w => w.Id == weddingId && w.Members.Any(m => m.UserId == userId))
            .SingleOrDefaultAsync(cancellationToken);

    // Read-only, so not tracked: EF skips the change-tracking work.
    public async Task<IReadOnlyList<Wedding>> ListForMemberAsync(Guid userId, CancellationToken cancellationToken) =>
        await db.Weddings
            .AsNoTracking()
            .Include(w => w.Members)
            .Where(w => w.Members.Any(m => m.UserId == userId))
            .ToListAsync(cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}
