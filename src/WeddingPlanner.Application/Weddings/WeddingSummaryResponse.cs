using WeddingPlanner.Domain.Weddings;

namespace WeddingPlanner.Application.Weddings;

/// <summary>One row in the "my weddings" list.</summary>
/// <param name="MyRole">The signed-in user's role in this wedding.</param>
public sealed record WeddingSummaryResponse(Guid Id, string Name, DateOnly? WeddingDate, WeddingRole MyRole);
