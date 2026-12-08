namespace WeddingPlanner.Application.Auth;

/// <summary>Issues access tokens for a signed-in user. Implemented in the Api, which owns JWT configuration.</summary>
public interface ITokenService
{
    TokenResponse CreateAccessToken(UserResponse user);
}
