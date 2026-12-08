namespace WeddingPlanner.Application.Auth;

/// <summary>
/// Limits shared by the validators (Application) and the database configuration and Identity options
/// (Infrastructure), so each rule is defined once.
/// </summary>
public static class UserConstraints
{
    public const int EmailMaxLength = 256; // Matches ASP.NET Core Identity's Email column.
    public const int PasswordMinLength = 8;
    public const int DisplayNameMaxLength = 100;
}
