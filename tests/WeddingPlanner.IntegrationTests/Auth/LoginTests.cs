using System.Net;
using System.Net.Http.Json;
using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using WeddingPlanner.Application.Auth;
using WeddingPlanner.IntegrationTests.Fixtures;

namespace WeddingPlanner.IntegrationTests.Auth;

public class LoginTests(WeddingPlannerApiFactory factory)
{
    private const string RegisterUrl = "/api/auth/register";
    private const string LoginUrl = "/api/auth/login";
    private const string Password = "Str0ng!Pass";
    private const int MaxFailedAttempts = 5; // Matches Lockout.MaxFailedAccessAttempts in Infrastructure.

    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Login_with_valid_credentials_returns_a_token_for_that_user()
    {
        var ct = TestContext.Current.CancellationToken;
        var user = await RegisterUserAsync(ct);

        var response = await _client.PostAsJsonAsync(LoginUrl, new LoginRequest(user.Email, Password), ct);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var token = await response.Content.ReadFromJsonAsync<TokenResponse>(ct);
        token!.ExpiresAtUtc.Should().BeCloseTo(DateTimeOffset.UtcNow.AddMinutes(60), TimeSpan.FromMinutes(1));

        var jwt = new JsonWebToken(token.AccessToken);
        jwt.Subject.Should().Be(user.Id.ToString());
        jwt.GetClaim(JwtRegisteredClaimNames.Email).Value.Should().Be(user.Email);
        jwt.GetClaim(JwtRegisteredClaimNames.Name).Value.Should().Be(user.DisplayName);
        jwt.Issuer.Should().Be("WeddingPlanner.Api");
        jwt.Audiences.Should().ContainSingle().Which.Should().Be("WeddingPlanner.Client");
    }

    [Fact]
    public async Task Login_with_a_wrong_password_returns_401_invalid_credentials()
    {
        var ct = TestContext.Current.CancellationToken;
        var user = await RegisterUserAsync(ct);

        var response = await _client.PostAsJsonAsync(LoginUrl, new LoginRequest(user.Email, "Wr0ng!Pass"), ct);

        await ShouldBeUnauthorizedAsync(response, "Auth.InvalidCredentials", ct);
    }

    [Fact]
    public async Task Login_with_an_unknown_email_returns_the_same_401_as_a_wrong_password()
    {
        var ct = TestContext.Current.CancellationToken;

        var response = await _client.PostAsJsonAsync(
            LoginUrl, new LoginRequest($"nobody-{Guid.NewGuid():N}@example.com", Password), ct);

        await ShouldBeUnauthorizedAsync(response, "Auth.InvalidCredentials", ct);
    }

    [Fact]
    public async Task Login_with_missing_fields_returns_400_with_errors_per_field()
    {
        var ct = TestContext.Current.CancellationToken;

        var response = await _client.PostAsJsonAsync(LoginUrl, new LoginRequest("", ""), ct);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(ct);
        problem!.Errors.Keys.Should().BeEquivalentTo("email", "password");
    }

    [Fact]
    public async Task Too_many_wrong_passwords_lock_the_account_even_for_the_right_password()
    {
        var ct = TestContext.Current.CancellationToken;
        var user = await RegisterUserAsync(ct);

        for (var attempt = 1; attempt <= MaxFailedAttempts; attempt++)
        {
            await _client.PostAsJsonAsync(LoginUrl, new LoginRequest(user.Email, "Wr0ng!Pass"), ct);
        }

        var response = await _client.PostAsJsonAsync(LoginUrl, new LoginRequest(user.Email, Password), ct);

        await ShouldBeUnauthorizedAsync(response, "Auth.LockedOut", ct);
    }

    [Fact]
    public async Task A_successful_login_resets_the_failed_attempt_count()
    {
        var ct = TestContext.Current.CancellationToken;
        var user = await RegisterUserAsync(ct);

        // One short of lockout, then a success, then one short again: never locked.
        await FailLoginAsync(user.Email, MaxFailedAttempts - 1, ct);
        await _client.PostAsJsonAsync(LoginUrl, new LoginRequest(user.Email, Password), ct);
        await FailLoginAsync(user.Email, MaxFailedAttempts - 1, ct);

        var response = await _client.PostAsJsonAsync(LoginUrl, new LoginRequest(user.Email, Password), ct);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private async Task<UserResponse> RegisterUserAsync(CancellationToken ct)
    {
        // The database is shared by all tests, so every test uses its own email.
        var request = new RegisterRequest($"user-{Guid.NewGuid():N}@example.com", Password, "Alice");
        var response = await _client.PostAsJsonAsync(RegisterUrl, request, ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<UserResponse>(ct))!;
    }

    private async Task FailLoginAsync(string email, int times, CancellationToken ct)
    {
        for (var attempt = 1; attempt <= times; attempt++)
        {
            await _client.PostAsJsonAsync(LoginUrl, new LoginRequest(email, "Wr0ng!Pass"), ct);
        }
    }

    private static async Task ShouldBeUnauthorizedAsync(HttpResponseMessage response, string expectedCode, CancellationToken ct)
    {
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(ct);
        problem!.Extensions["code"]!.ToString().Should().Be(expectedCode);
    }
}
