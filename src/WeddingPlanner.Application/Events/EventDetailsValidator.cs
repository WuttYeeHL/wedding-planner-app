using FluentValidation;
using WeddingPlanner.Domain.Events;

namespace WeddingPlanner.Application.Events;

/// <summary>
/// Rules shared by creating and updating an event. Rejects bad input with a 400 before it reaches
/// <see cref="WeddingEvent"/>, whose guards throw. These rules are at least as strict as the entity's
/// (lengths are checked before trimming), so a request that passes here never makes it throw.
/// </summary>
public abstract class EventDetailsValidator<T> : AbstractValidator<T>
    where T : IEventDetails
{
    protected EventDetailsValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        // NotEmpty also rejects null and whitespace-only names.
        RuleFor(r => r.Name)
            .NotEmpty()
            .MaximumLength(EventConstraints.NameMaxLength);

        // Optional: null and blank are fine (the entity stores blank as null); only the length is limited.
        RuleFor(r => r.VenueName)
            .MaximumLength(EventConstraints.VenueNameMaxLength);

        RuleFor(r => r.VenueAddress)
            .MaximumLength(EventConstraints.VenueAddressMaxLength);
    }
}
