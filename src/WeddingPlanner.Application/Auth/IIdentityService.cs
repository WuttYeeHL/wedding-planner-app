using WeddingPlanner.Application.Common;

namespace WeddingPlanner.Application.Auth;

/// <summary>
/// User account operations. Implemented in Infrastructure with ASP.NET Core Identity,
/// so Application does not depend on Identity or EF Core.
/// </summary>
public interface IIdentityService
{
    /// <summary>Creates an account. Fails with <see cref="AuthErrors.EmailAlreadyInUse"/> or a validation error.</summary>
    Task<Result<UserResponse>> CreateUserAsync(string email, string password, string displayName, CancellationToken cancellationToken);

    /// <summary>
    /// Checks an email and password, applying the lockout rules.
    /// Fails with <see cref="AuthErrors.InvalidCredentials"/> or <see cref="AuthErrors.LockedOut"/>.
    /// </summary>
    Task<Result<UserResponse>> CheckCredentialsAsync(string email, string password, CancellationToken cancellationToken);

    /// <summary>Finds an account by id, or returns null if it does not exist.</summary>
    Task<UserResponse?> FindUserAsync(Guid userId, CancellationToken cancellationToken);
}
