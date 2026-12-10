namespace WeddingPlanner.Application.Events;

/// <summary>The shared event rules; a separate class so DI can resolve IValidator&lt;UpdateEventRequest&gt;.</summary>
public sealed class UpdateEventRequestValidator : EventDetailsValidator<UpdateEventRequest>;
