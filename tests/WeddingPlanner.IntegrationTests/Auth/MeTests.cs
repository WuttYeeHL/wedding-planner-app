using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using AwesomeAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using WeddingPlanner.Application.Auth;
using WeddingPlanner.Infrastructure.Identity;
using WeddingPlanner.IntegrationTests.Fixtures;

namespace WeddingPlanner.IntegrationTests.Auth;

public class MeTests(WeddingPlannerApiFactory factory)
{
    private const string MeUrl = "/api/auth/me";
    private const string Password = "Str0ng!Pass";

    // Must match the "Jwt" section in the Api's appsettings.json.
    private const string Issuer = "WeddingPlanner.Api";
    private const string Audience = "WeddingPlanner.Client";

    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Me_with_a_valid_token_returns_the_signed_in_user()
    {
        var ct = TestContext.Current.CancellationToken;
        var (user, token) = await RegisterAndLoginAsync(ct);

        var response = await GetMeAsync(token, ct);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var me = await response.Content.ReadFromJsonAsync<UserResponse>(ct);
        me.Should().Be(user);
    }

    [Fact]
    public async Task Me_without_a_token_returns_401_with_a_bearer_challenge()
    {
        var ct = TestContext.Current.CancellationToken;

        var response = await _client.GetAsync(MeUrl, ct);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        response.Headers.WwwAuthenticate.Should().ContainSingle().Which.Scheme.Should().Be("Bearer");
    }

    [Fact]
    public async Task Me_with_a_malformed_token_returns_401()
    {
        var response = await GetMeAsync("not-a-jwt", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Me_with_a_hand_made_token_using_the_correct_settings_returns_200()
    {
        // Control for the tests below: proves CreateToken makes valid tokens, so each 401 below
        // is caused by the one setting that test changes.
        var ct = TestContext.Current.CancellationToken;
        var (user, _) = await RegisterAndLoginAsync(ct);

        var response = await GetMeAsync(CreateToken(user.Id, factory.JwtSigningKey), ct);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Me_with_a_token_signed_by_a_different_key_returns_401()
    {
        var ct = TestContext.Current.CancellationToken;
        var (user, _) = await RegisterAndLoginAsync(ct);
        var forgedKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

        var response = await GetMeAsync(CreateToken(user.Id, forgedKey), ct);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Me_with_an_expired_token_returns_401()
    {
        var ct = TestContext.Current.CancellationToken;
        var (user, _) = await RegisterAndLoginAsync(ct);
        // Expired 5 minutes ago: beyond the API's 30-second clock skew.
        var expiresAt = DateTime.UtcNow.AddMinutes(-5);

        var response = await GetMeAsync(CreateToken(user.Id, factory.JwtSigningKey, expiresAt: expiresAt), ct);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Me_with_a_token_for_another_audience_returns_401()
    {
        var ct = TestContext.Current.CancellationToken;
        var (user, _) = await RegisterAndLoginAsync(ct);

        var response = await GetMeAsync(CreateToken(user.Id, factory.JwtSigningKey, audience: "SomeOtherApp"), ct);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Me_with_a_valid_token_for_a_deleted_account_returns_401_user_not_found()
    {
        var ct = TestContext.Current.CancellationToken;
        var (user, token) = await RegisterAndLoginAsync(ct);
        await DeleteUserAsync(user.Id);

        var response = await GetMeAsync(token, ct);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        var problem = await response.Content.ReadFromJsonAsync<Microsoft.AspNetCore.Mvc.ProblemDetails>(ct);
        problem!.Extensions["code"]!.ToString().Should().Be("Auth.UserNotFound");
    }

    private async Task<HttpResponseMessage> GetMeAsync(string token, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, MeUrl);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await _client.SendAsync(request, ct);
    }

    private async Task<(UserResponse User, string Token)> RegisterAndLoginAsync(CancellationToken ct)
    {
        // The database is shared by all tests, so every test uses its own email.
        var email = $"user-{Guid.NewGuid():N}@example.com";

        var register = await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(email, Password, "Alice"), ct);
        register.EnsureSuccessStatusCode();
        var user = (await register.Content.ReadFromJsonAsync<UserResponse>(ct))!;

        var login = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, Password), ct);
        login.EnsureSuccessStatusCode();
        var token = (await login.Content.ReadFromJsonAsync<TokenResponse>(ct))!;

        return (user, token.AccessToken);
    }

    /// <summary>Builds a token by hand, so a test can change one thing (key, expiry, audience) at a time.</summary>
    private static string CreateToken(Guid userId, string signingKey, DateTime? expiresAt = null, string audience = Audience)
    {
        var expires = expiresAt ?? DateTime.UtcNow.AddMinutes(60);
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey));

        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = audience,
            IssuedAt = expires.AddMinutes(-60),
            NotBefore = expires.AddMinutes(-60),
            Expires = expires,
            Claims = new Dictionary<string, object> { [JwtRegisteredClaimNames.Sub] = userId.ToString() },
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256),
        });
    }

    private async Task DeleteUserAsync(Guid userId)
    {
        using var scope = factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByIdAsync(userId.ToString());
        var result = await userManager.DeleteAsync(user!);
        result.Succeeded.Should().BeTrue();
    }
}
