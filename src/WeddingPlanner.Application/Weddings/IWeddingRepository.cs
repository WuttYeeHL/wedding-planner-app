using WeddingPlanner.Domain.Weddings;

namespace WeddingPlanner.Application.Weddings;

/// <summary>
/// Stores and loads weddings. Implemented in Infrastructure with EF Core.
/// Reads take the user's id and only return weddings that user is a member of:
/// this is where "the user belongs to the wedding" is enforced, so a caller cannot forget it.
/// </summary>
public interface IWeddingRepository
{
    /// <summary>Starts tracking a new wedding; it is written to the database by <see cref="SaveChangesAsync"/>.</summary>
    void Add(Wedding wedding);

    /// <summary>The wedding with its members, or null if it does not exist or the user is not a member.</summary>
    Task<Wedding?> GetForMemberAsync(Guid weddingId, Guid userId, CancellationToken cancellationToken);

    /// <summary>Every wedding the user is a member of, with their members.</summary>
    Task<IReadOnlyList<Wedding>> ListForMemberAsync(Guid userId, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
