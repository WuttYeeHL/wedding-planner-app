using WeddingPlanner.Application.Common;

namespace WeddingPlanner.Application.Auth;

public static class AuthErrors
{
    public static readonly Error EmailAlreadyInUse =
        Error.Conflict("Auth.EmailAlreadyInUse", "An account with this email already exists.");

    // Same error for "no such email" and "wrong password", so login does not reveal which emails have accounts.
    public static readonly Error InvalidCredentials =
        Error.Unauthorized("Auth.InvalidCredentials", "Email or password is incorrect.");

    // The token is valid but its account was deleted after the token was issued.
    public static readonly Error UserNotFound =
        Error.Unauthorized("Auth.UserNotFound", "The signed-in account no longer exists.");

    public static readonly Error LockedOut =
        Error.Unauthorized("Auth.LockedOut", "Too many failed sign-in attempts. Try again in a few minutes.");
}
