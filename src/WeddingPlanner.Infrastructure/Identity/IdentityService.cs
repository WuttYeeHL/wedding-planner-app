using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using WeddingPlanner.Application.Auth;
using WeddingPlanner.Application.Common;

namespace WeddingPlanner.Infrastructure.Identity;

public sealed class IdentityService(UserManager<ApplicationUser> userManager) : IIdentityService
{
    // SQL Server error numbers for a duplicate key in a unique index / unique constraint.
    private const int UniqueIndexViolation = 2601;
    private const int UniqueConstraintViolation = 2627;

    public async Task<Result<UserResponse>> CreateUserAsync(
        string email, string password, string displayName, CancellationToken cancellationToken)
    {
        // UserManager methods take no CancellationToken, so check once before doing any work.
        cancellationToken.ThrowIfCancellationRequested();

        // The email doubles as the Identity user name, which Identity requires and keeps unique.
        var user = new ApplicationUser { UserName = email, Email = email, DisplayName = displayName };

        IdentityResult result;
        try
        {
            result = await userManager.CreateAsync(user, password);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: UniqueIndexViolation or UniqueConstraintViolation })
        {
            // Two sign-ups with the same email at the same moment: both pass Identity's "is it taken?" check,
            // and the unique EmailIndex rejects the second insert.
            return AuthErrors.EmailAlreadyInUse;
        }

        if (result.Succeeded)
        {
            return new UserResponse(user.Id, email, displayName);
        }

        if (result.Errors.Any(e => e.Code is nameof(IdentityErrorDescriber.DuplicateEmail)
                                       or nameof(IdentityErrorDescriber.DuplicateUserName)))
        {
            return AuthErrors.EmailAlreadyInUse;
        }

        // Remaining Identity errors are about the password (strength rules) or the email (format).
        return Error.Validation(result.Errors
            .GroupBy(e => e.Code.StartsWith("Password", StringComparison.Ordinal)
                ? nameof(RegisterRequest.Password)
                : nameof(RegisterRequest.Email))
            .ToDictionary(group => group.Key, group => group.Select(e => e.Description).ToArray()));
    }

    public async Task<Result<UserResponse>> CheckCredentialsAsync(
        string email, string password, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            return AuthErrors.InvalidCredentials;
        }

        // Check lockout before the password, so a locked account cannot be used to keep guessing.
        if (await userManager.IsLockedOutAsync(user))
        {
            return AuthErrors.LockedOut;
        }

        if (!await userManager.CheckPasswordAsync(user, password))
        {
            // Counts the failure; on reaching Lockout.MaxFailedAccessAttempts, Identity locks the account
            // for Lockout.DefaultLockoutTimeSpan and resets the count.
            await userManager.AccessFailedAsync(user);

            return await userManager.IsLockedOutAsync(user)
                ? AuthErrors.LockedOut
                : AuthErrors.InvalidCredentials;
        }

        // A successful sign-in clears earlier failures, so they do not add up across days.
        if (user.AccessFailedCount > 0)
        {
            await userManager.ResetAccessFailedCountAsync(user);
        }

        return new UserResponse(user.Id, user.Email!, user.DisplayName);
    }

    public async Task<UserResponse?> FindUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await userManager.FindByIdAsync(userId.ToString());

        return user is null ? null : new UserResponse(user.Id, user.Email!, user.DisplayName);
    }
}
