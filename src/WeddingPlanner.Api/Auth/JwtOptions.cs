using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace WeddingPlanner.Api.Auth;

/// <summary>
/// Bound from the "Jwt" configuration section. Issuer, audience and lifetime live in appsettings.json;
/// SigningKey is a secret: user-secrets locally, Azure Key Vault in the cloud.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    // HMAC-SHA256 needs a key of at least 256 bits (32 bytes); the library rejects shorter keys.
    public const int MinimumSigningKeyBytes = 32;

    public string Issuer { get; set; } = string.Empty;

    public string Audience { get; set; } = string.Empty;

    public string SigningKey { get; set; } = string.Empty;

    public int AccessTokenLifetimeMinutes { get; set; } = 60;

    public SymmetricSecurityKey CreateSigningKey() => new(Encoding.UTF8.GetBytes(SigningKey));
}
