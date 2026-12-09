namespace WeddingPlanner.Application.Weddings;

/// <param name="WeddingDate">Optional: the couple may not have a date yet.</param>
/// <param name="TotalBudget">In NZD.</param>
public sealed record CreateWeddingRequest(string Name, DateOnly? WeddingDate, decimal TotalBudget);
