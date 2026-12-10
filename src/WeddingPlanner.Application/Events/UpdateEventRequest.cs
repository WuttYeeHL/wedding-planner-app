namespace WeddingPlanner.Application.Events;

/// <summary>
/// Replaces every editable field of an event (PUT semantics): a field left out or null is cleared, not kept.
/// </summary>
/// <param name="Date">Optional: the date may not be set yet.</param>
/// <param name="StartTime">Optional local start time at the venue (New Zealand time), not UTC.</param>
public sealed record UpdateEventRequest(
    string Name,
    DateOnly? Date,
    TimeOnly? StartTime,
    string? VenueName,
    string? VenueAddress) : IEventDetails;
