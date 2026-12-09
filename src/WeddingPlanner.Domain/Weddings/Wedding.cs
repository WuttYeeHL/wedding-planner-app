namespace WeddingPlanner.Domain.Weddings;

/// <summary>
/// A wedding being planned: the shared workspace that events, guests, budget and tasks belong to.
/// Only <see cref="Create"/> makes a new one, so every wedding starts valid and with an Owner.
/// </summary>
public class Wedding
{
    private readonly List<WeddingMember> _members = [];

    // For EF Core.
    private Wedding()
    {
    }

    private Wedding(Guid id, string name, DateOnly? weddingDate, decimal totalBudget, DateTime createdAtUtc)
    {
        Id = id;
        Name = name;
        WeddingDate = weddingDate;
        TotalBudget = totalBudget;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    /// <summary>Optional: couples often start planning before the date is set.</summary>
    public DateOnly? WeddingDate { get; private set; }

    /// <summary>Total budget in NZD.</summary>
    public decimal TotalBudget { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public IReadOnlyCollection<WeddingMember> Members => _members.AsReadOnly();

    /// <summary>
    /// Creates a wedding and makes its creator the Owner.
    /// The current time is passed in (rather than read from the clock here) so tests control it.
    /// Invalid arguments throw: user input is checked by the Application validator first,
    /// so reaching these guards means a bug, not bad input.
    /// </summary>
    public static Wedding Create(
        string name,
        DateOnly? weddingDate,
        decimal totalBudget,
        Guid creatorUserId,
        DateTime utcNow)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        var trimmedName = name.Trim();
        if (trimmedName.Length > WeddingConstraints.NameMaxLength)
        {
            throw new ArgumentException(
                $"Name must be at most {WeddingConstraints.NameMaxLength} characters.", nameof(name));
        }

        ArgumentOutOfRangeException.ThrowIfNegative(totalBudget);

        if (creatorUserId == Guid.Empty)
        {
            throw new ArgumentException("Creator user id is required.", nameof(creatorUserId));
        }

        if (utcNow.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Time must be in UTC.", nameof(utcNow));
        }

        var wedding = new Wedding(Guid.NewGuid(), trimmedName, weddingDate, totalBudget, utcNow);
        wedding._members.Add(new WeddingMember(wedding.Id, creatorUserId, WeddingRole.Owner, utcNow));

        return wedding;
    }
}
