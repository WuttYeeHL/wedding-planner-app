namespace WeddingPlanner.Application.Auth;

/// <summary>A signed JWT access token. The client sends it as "Authorization: Bearer {AccessToken}".</summary>
public sealed record TokenResponse(string AccessToken, DateTimeOffset ExpiresAtUtc);
