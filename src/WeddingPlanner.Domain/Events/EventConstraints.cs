namespace WeddingPlanner.Domain.Events;

/// <summary>Limits shared by the entity, the validator and the database columns.</summary>
public static class EventConstraints
{
    public const int NameMaxLength = 200;

    public const int VenueNameMaxLength = 200;

    public const int VenueAddressMaxLength = 500;
}
