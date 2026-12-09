using WeddingPlanner.Application.Common;

namespace WeddingPlanner.Application.Weddings;

public static class WeddingErrors
{
    // Same error whether the wedding does not exist or the user is not a member,
    // so a wedding id cannot be used to find out that a wedding exists.
    public static readonly Error NotFound =
        Error.NotFound("Wedding.NotFound", "The wedding was not found.");
}
