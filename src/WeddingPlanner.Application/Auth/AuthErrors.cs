using WeddingPlanner.Application.Common;

namespace WeddingPlanner.Application.Auth;

public static class AuthErrors
{
    public static readonly Error EmailAlreadyInUse =
        Error.Conflict("Auth.EmailAlreadyInUse", "An account with this email already exists.");
}
