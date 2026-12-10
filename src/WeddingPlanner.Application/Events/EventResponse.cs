namespace WeddingPlanner.Application.Events;

/// <summary>An event's details.</summary>
/// <param name="StartTime">Local start time at the venue (New Zealand time), not UTC.</param>
public sealed record EventResponse(
    Guid Id,
    Guid WeddingId,
    string Name,
    DateOnly? Date,
    TimeOnly? StartTime,
    string? VenueName,
    string? VenueAddress,
    DateTime CreatedAtUtc);
