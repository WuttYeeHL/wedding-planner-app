namespace WeddingPlanner.Domain.Events;

/// <summary>
/// One event of a wedding, such as a tea ceremony, the ceremony or the reception.
/// Named WeddingEvent rather than Event so it is not confused with C#'s <c>event</c> keyword or with domain events.
/// It is its own aggregate: it refers to its wedding by id only, so guests and RSVPs can reference
/// an event without loading the whole wedding.
/// </summary>
public class WeddingEvent
{
    // For EF Core.
    private WeddingEvent()
    {
    }

    private WeddingEvent(Guid id, Guid weddingId, DateTime createdAtUtc)
    {
        Id = id;
        WeddingId = weddingId;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }

    public Guid WeddingId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    /// <summary>Optional: the date may not be set yet.</summary>
    public DateOnly? Date { get; private set; }

    /// <summary>Optional local start time at the venue (New Zealand time), not UTC.</summary>
    public TimeOnly? StartTime { get; private set; }

    public string? VenueName { get; private set; }

    public string? VenueAddress { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>
    /// Creates an event for a wedding. The caller must already have checked that the user belongs to the wedding.
    /// Invalid arguments throw: user input is checked by the Application validator first,
    /// so reaching these guards means a bug, not bad input.
    /// </summary>
    public static WeddingEvent Create(
        Guid weddingId,
        string name,
        DateOnly? date,
        TimeOnly? startTime,
        string? venueName,
        string? venueAddress,
        DateTime utcNow)
    {
        if (weddingId == Guid.Empty)
        {
            throw new ArgumentException("Wedding id is required.", nameof(weddingId));
        }

        if (utcNow.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Time must be in UTC.", nameof(utcNow));
        }

        var weddingEvent = new WeddingEvent(Guid.NewGuid(), weddingId, utcNow);
        weddingEvent.Update(name, date, startTime, venueName, venueAddress);

        return weddingEvent;
    }

    /// <summary>
    /// Replaces the event's details. The wedding it belongs to and its creation time never change.
    /// Blank optional text is stored as null, so "no venue" has a single representation.
    /// </summary>
    public void Update(
        string name,
        DateOnly? date,
        TimeOnly? startTime,
        string? venueName,
        string? venueAddress)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        var trimmedName = name.Trim();
        EnsureMaxLength(trimmedName, EventConstraints.NameMaxLength, nameof(name));

        var trimmedVenueName = TrimToNull(venueName);
        EnsureMaxLength(trimmedVenueName, EventConstraints.VenueNameMaxLength, nameof(venueName));

        var trimmedVenueAddress = TrimToNull(venueAddress);
        EnsureMaxLength(trimmedVenueAddress, EventConstraints.VenueAddressMaxLength, nameof(venueAddress));

        // Assign only after every check has passed, so a failed update leaves the event unchanged.
        Name = trimmedName;
        Date = date;
        StartTime = startTime;
        VenueName = trimmedVenueName;
        VenueAddress = trimmedVenueAddress;
    }

    private static string? TrimToNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static void EnsureMaxLength(string? value, int maxLength, string paramName)
    {
        if (value is not null && value.Length > maxLength)
        {
            throw new ArgumentException($"Must be at most {maxLength} characters.", paramName);
        }
    }
}
