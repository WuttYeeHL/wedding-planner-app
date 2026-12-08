using FluentValidation;
using WeddingPlanner.Application.Common;

namespace WeddingPlanner.Application.Auth;

/// <summary>Auth use cases. Validates input, then delegates account work to <see cref="IIdentityService"/>.</summary>
public sealed class AuthService(IValidator<RegisterRequest> registerValidator, IIdentityService identityService)
{
    public async Task<Result<UserResponse>> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        var validation = await registerValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToError();
        }

        return await identityService.CreateUserAsync(
            request.Email.Trim(),
            request.Password,
            request.DisplayName.Trim(),
            cancellationToken);
    }
}
