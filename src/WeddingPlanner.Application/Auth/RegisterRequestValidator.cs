using FluentValidation;

namespace WeddingPlanner.Application.Auth;

/// <summary>
/// Checks the shape of the request. Password strength rules (digit, upper case, symbol) are left to
/// ASP.NET Core Identity so they are defined in one place; its errors are returned in the same format.
/// </summary>
public sealed class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        // Stop at the first failing rule per property, e.g. an empty email is not also reported as "not an email".
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(r => r.Email)
            .NotEmpty()
            .MaximumLength(UserConstraints.EmailMaxLength)
            .EmailAddress();

        RuleFor(r => r.Password)
            .NotEmpty()
            .MinimumLength(UserConstraints.PasswordMinLength);

        RuleFor(r => r.DisplayName)
            .NotEmpty()
            .MaximumLength(UserConstraints.DisplayNameMaxLength);
    }
}
