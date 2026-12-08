using FluentValidation;

namespace WeddingPlanner.Application.Auth;

/// <summary>
/// Only checks that both fields are present. Format and strength rules belong to registration;
/// on login, a wrong value simply fails the credential check.
/// </summary>
public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(r => r.Email).NotEmpty();
        RuleFor(r => r.Password).NotEmpty();
    }
}
