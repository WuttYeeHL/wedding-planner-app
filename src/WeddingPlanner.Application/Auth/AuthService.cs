using FluentValidation;
using WeddingPlanner.Application.Common;

namespace WeddingPlanner.Application.Auth;

/// <summary>
/// Auth use cases. Validates input, delegates account work to <see cref="IIdentityService"/>
/// and token creation to <see cref="ITokenService"/>.
/// </summary>
public sealed class AuthService(
    IValidator<RegisterRequest> registerValidator,
    IValidator<LoginRequest> loginValidator,
    IIdentityService identityService,
    ITokenService tokenService)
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

    public async Task<Result<TokenResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var validation = await loginValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToError();
        }

        var credentials = await identityService.CheckCredentialsAsync(request.Email.Trim(), request.Password, cancellationToken);
        if (!credentials.IsSuccess)
        {
            return credentials.Error;
        }

        return tokenService.CreateAccessToken(credentials.Value);
    }
}
