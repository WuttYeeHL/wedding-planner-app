namespace WeddingPlanner.Domain.Weddings;

/// <summary>
/// Links a user to a wedding with a role. The user is referred to only by id:
/// the account itself lives in Infrastructure (ASP.NET Core Identity).
/// </summary>
public class WeddingMember
{
    // For EF Core.
    private WeddingMember()
    {
    }

    // Internal: members are only created through Wedding, so the wedding can enforce its rules.
    internal WeddingMember(Guid weddingId, Guid userId, WeddingRole role, DateTime joinedAtUtc)
    {
        WeddingId = weddingId;
        UserId = userId;
        Role = role;
        JoinedAtUtc = joinedAtUtc;
    }

    public Guid WeddingId { get; private set; }

    public Guid UserId { get; private set; }

    public WeddingRole Role { get; private set; }

    public DateTime JoinedAtUtc { get; private set; }
}
