using WeddingPlanner.Application.Common;

namespace WeddingPlanner.Application.Events;

public static class EventErrors
{
    // Same error whether the event does not exist, belongs to another wedding, or the user is not a member,
    // so an event id cannot be used to find out that an event exists.
    public static readonly Error NotFound =
        Error.NotFound("Event.NotFound", "The event was not found.");
}
