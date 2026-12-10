namespace WeddingPlanner.Application.Events;

/// <param name="Date">Optional: the date may not be set yet.</param>
/// <param name="StartTime">Optional local start time at the venue (New Zealand time), not UTC.</param>
public sealed record CreateEventRequest(
    string Name,
    DateOnly? Date,
    TimeOnly? StartTime,
    string? VenueName,
    string? VenueAddress) : IEventDetails;
