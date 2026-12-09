using System.Net.Http.Headers;
using System.Net.Http.Json;
using AwesomeAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using WeddingPlanner.Application.Auth;
using WeddingPlanner.Infrastructure.Identity;

namespace WeddingPlanner.IntegrationTests.Fixtures;

/// <summary>Creates users for tests that need one but are not about sign-up.</summary>
public static class TestUsers
{
    private const string Password = "Str0ng!Pass";

    /// <summary>
    /// Registers and logs in a new user through the real API, and returns an HttpClient that sends their token.
    /// For endpoint tests: the token is real, so authentication is tested too.
    /// </summary>
    public static async Task<HttpClient> CreateSignedInClientAsync(
        WeddingPlannerApiFactory factory, CancellationToken cancellationToken)
    {
        var client = factory.CreateClient();
        var email = $"user-{Guid.NewGuid():N}@example.com";

        var register = await client.PostAsJsonAsync(
            "/api/auth/register", new RegisterRequest(email, Password, "Test User"), cancellationToken);
        register.EnsureSuccessStatusCode();

        var login = await client.PostAsJsonAsync(
            "/api/auth/login", new LoginRequest(email, Password), cancellationToken);
        login.EnsureSuccessStatusCode();
        var token = (await login.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken))!;

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);
        return client;
    }

    /// <summary>Creates a user directly in the database (no HTTP), for persistence tests.</summary>
    public static async Task<Guid> CreateAsync(WeddingPlannerApiFactory factory, CancellationToken cancellationToken)
    {
        using var scope = factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        // Unique email per call: tests share one database.
        var email = $"{Guid.NewGuid():N}@example.com";
        var user = new ApplicationUser { UserName = email, Email = email, DisplayName = "Test User" };

        // UserManager.CreateAsync takes no CancellationToken, so check it before starting.
        cancellationToken.ThrowIfCancellationRequested();
        var result = await userManager.CreateAsync(user);
        result.Succeeded.Should().BeTrue(string.Join(", ", result.Errors.Select(e => e.Description)));

        return user.Id;
    }
}
