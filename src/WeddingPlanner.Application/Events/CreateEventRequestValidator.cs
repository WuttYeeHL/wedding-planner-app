namespace WeddingPlanner.Application.Events;

/// <summary>The shared event rules; a separate class so DI can resolve IValidator&lt;CreateEventRequest&gt;.</summary>
public sealed class CreateEventRequestValidator : EventDetailsValidator<CreateEventRequest>;
