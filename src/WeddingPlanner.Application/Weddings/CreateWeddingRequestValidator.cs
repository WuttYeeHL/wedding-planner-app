using FluentValidation;
using WeddingPlanner.Domain.Weddings;

namespace WeddingPlanner.Application.Weddings;

/// <summary>
/// Rejects bad input with a 400 before it reaches <see cref="Wedding.Create"/>, whose guards throw.
/// These rules are at least as strict as the entity's, so a request that passes here never makes it throw.
/// </summary>
public sealed class CreateWeddingRequestValidator : AbstractValidator<CreateWeddingRequest>
{
    // Matches the decimal(18,2) budget column.
    private const int BudgetPrecision = 18;
    private const int BudgetScale = 2;

    public CreateWeddingRequestValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        // NotEmpty also rejects null and whitespace-only names.
        RuleFor(r => r.Name)
            .NotEmpty()
            .MaximumLength(WeddingConstraints.NameMaxLength);

        // PrecisionScale rejects amounts that would not fit the column, including more than 2 decimal places (cents).
        RuleFor(r => r.TotalBudget)
            .GreaterThanOrEqualTo(0m)
            .PrecisionScale(BudgetPrecision, BudgetScale, ignoreTrailingZeros: true);
    }
}
