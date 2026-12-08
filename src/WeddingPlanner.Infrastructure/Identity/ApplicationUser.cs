using Microsoft.AspNetCore.Identity;

namespace WeddingPlanner.Infrastructure.Identity;

/// <summary>
/// The account a person signs in with. Lives in Infrastructure because it depends on ASP.NET Core Identity;
/// the Domain refers to users only by their <see cref="Guid"/> id.
/// </summary>
public class ApplicationUser : IdentityUser<Guid>
{
    public string DisplayName { get; set; } = string.Empty;
}
