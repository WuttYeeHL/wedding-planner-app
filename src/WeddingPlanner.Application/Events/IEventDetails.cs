namespace WeddingPlanner.Application.Events;

/// <summary>
/// The editable fields of an event, shared by <see cref="CreateEventRequest"/> and <see cref="UpdateEventRequest"/>
/// so both are checked by the same rules in <see cref="EventDetailsValidator{T}"/>.
/// </summary>
public interface IEventDetails
{
    string Name { get; }

    DateOnly? Date { get; }

    TimeOnly? StartTime { get; }

    string? VenueName { get; }

    string? VenueAddress { get; }
}
