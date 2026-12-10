using FluentValidation;
using WeddingPlanner.Application.Common;
using WeddingPlanner.Application.Weddings;
using WeddingPlanner.Domain.Events;

namespace WeddingPlanner.Application.Events;

/// <summary>
/// Event use cases for a member of a wedding. Every member (Owner, Partner, Planner) can manage events.
/// Membership is checked before validation, so a non-member gets 404 rather than learning anything from a 400.
/// </summary>
public sealed class EventService(
    IValidator<CreateEventRequest> createValidator,
    IValidator<UpdateEventRequest> updateValidator,
    IWeddingRepository weddingRepository,
    IEventRepository eventRepository,
    TimeProvider timeProvider)
{
    /// <summary>
    /// Adds an event to the wedding, or <see cref="WeddingErrors.NotFound"/> if the wedding does not exist
    /// or the user is not a member.
    /// </summary>
    public async Task<Result<EventResponse>> CreateAsync(
        Guid weddingId, Guid userId, CreateEventRequest request, CancellationToken cancellationToken)
    {
        // Reuses the wedding's membership-scoped lookup. Loading the wedding also gives the user's role,
        // which role-based rules (e.g. only Owners can delete) will need later.
        var wedding = await weddingRepository.GetForMemberAsync(weddingId, userId, cancellationToken);
        if (wedding is null)
        {
            return WeddingErrors.NotFound;
        }

        var validation = await createValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToError();
        }

        var weddingEvent = WeddingEvent.Create(
            wedding.Id,
            request.Name,
            request.Date,
            request.StartTime,
            request.VenueName,
            request.VenueAddress,
            timeProvider.GetUtcNow().UtcDateTime);

        eventRepository.Add(weddingEvent);
        await eventRepository.SaveChangesAsync(cancellationToken);

        return ToResponse(weddingEvent);
    }

    /// <summary>
    /// The wedding's events in running order: by date, then start time (undated or untimed last), then name.
    /// <see cref="WeddingErrors.NotFound"/> if the wedding does not exist or the user is not a member,
    /// so a non-member is not told "no events".
    /// </summary>
    public async Task<Result<IReadOnlyList<EventResponse>>> ListAsync(
        Guid weddingId, Guid userId, CancellationToken cancellationToken)
    {
        var wedding = await weddingRepository.GetForMemberAsync(weddingId, userId, cancellationToken);
        if (wedding is null)
        {
            return WeddingErrors.NotFound;
        }

        var events = await eventRepository.ListForMemberAsync(weddingId, userId, cancellationToken);

        // Sorted here rather than in SQL so the ordering rule lives in the Application layer and is unit tested.
        return events
            .OrderBy(e => e.Date is null)
            .ThenBy(e => e.Date)
            .ThenBy(e => e.StartTime is null)
            .ThenBy(e => e.StartTime)
            .ThenBy(e => e.Name, StringComparer.OrdinalIgnoreCase)
            .Select(ToResponse)
            .ToList();
    }

    /// <summary>The event, or <see cref="EventErrors.NotFound"/>.</summary>
    public async Task<Result<EventResponse>> GetByIdAsync(
        Guid weddingId, Guid eventId, Guid userId, CancellationToken cancellationToken)
    {
        var weddingEvent = await eventRepository.GetForMemberAsync(weddingId, eventId, userId, cancellationToken);

        return weddingEvent is null ? EventErrors.NotFound : ToResponse(weddingEvent);
    }

    /// <summary>Replaces the event's details, or <see cref="EventErrors.NotFound"/>.</summary>
    public async Task<Result<EventResponse>> UpdateAsync(
        Guid weddingId, Guid eventId, Guid userId, UpdateEventRequest request, CancellationToken cancellationToken)
    {
        var weddingEvent = await eventRepository.GetForMemberAsync(weddingId, eventId, userId, cancellationToken);
        if (weddingEvent is null)
        {
            return EventErrors.NotFound;
        }

        var validation = await updateValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToError();
        }

        weddingEvent.Update(request.Name, request.Date, request.StartTime, request.VenueName, request.VenueAddress);
        await eventRepository.SaveChangesAsync(cancellationToken);

        return ToResponse(weddingEvent);
    }

    /// <summary>Deletes the event, or <see cref="EventErrors.NotFound"/>.</summary>
    public async Task<Result> DeleteAsync(
        Guid weddingId, Guid eventId, Guid userId, CancellationToken cancellationToken)
    {
        var weddingEvent = await eventRepository.GetForMemberAsync(weddingId, eventId, userId, cancellationToken);
        if (weddingEvent is null)
        {
            return EventErrors.NotFound;
        }

        eventRepository.Remove(weddingEvent);
        await eventRepository.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    private static EventResponse ToResponse(WeddingEvent weddingEvent) =>
        new(
            weddingEvent.Id,
            weddingEvent.WeddingId,
            weddingEvent.Name,
            weddingEvent.Date,
            weddingEvent.StartTime,
            weddingEvent.VenueName,
            weddingEvent.VenueAddress,
            weddingEvent.CreatedAtUtc);
}
