using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;

namespace WeddingPlanner.Api.Auth;

public static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// The signed-in user's id, from the token's "sub" claim. Only call on authenticated requests:
    /// every token this API issues has a valid "sub", so a missing one is a bug, not bad input.
    /// </summary>
    public static Guid GetUserId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(JwtRegisteredClaimNames.Sub), out var userId)
            ? userId
            : throw new InvalidOperationException("The authenticated user has no valid 'sub' claim.");
}
