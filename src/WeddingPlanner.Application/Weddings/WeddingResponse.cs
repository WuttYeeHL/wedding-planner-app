using WeddingPlanner.Domain.Weddings;

namespace WeddingPlanner.Application.Weddings;

/// <summary>A wedding's details, as seen by one member.</summary>
/// <param name="TotalBudget">In NZD.</param>
/// <param name="MyRole">The signed-in user's role in this wedding.</param>
public sealed record WeddingResponse(
    Guid Id,
    string Name,
    DateOnly? WeddingDate,
    decimal TotalBudget,
    DateTime CreatedAtUtc,
    WeddingRole MyRole);
