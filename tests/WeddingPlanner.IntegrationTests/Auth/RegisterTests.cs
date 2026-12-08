using System.Net;
using System.Net.Http.Json;
using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WeddingPlanner.Application.Auth;
using WeddingPlanner.Infrastructure.Persistence;
using WeddingPlanner.IntegrationTests.Fixtures;

namespace WeddingPlanner.IntegrationTests.Auth;

public class RegisterTests(WeddingPlannerApiFactory factory)
{
    private const string RegisterUrl = "/api/auth/register";

    private readonly HttpClient _client = factory.CreateClient();

    // The database is shared by all tests, so every test uses its own email.
    private static string UniqueEmail() => $"user-{Guid.NewGuid():N}@example.com";

    private static RegisterRequest ValidRequest(string email) => new(email, "Str0ng!Pass", "Alice");

    [Fact]
    public async Task Register_with_valid_details_returns_201_with_the_new_user()
    {
        var ct = TestContext.Current.CancellationToken;
        var email = UniqueEmail();

        var response = await _client.PostAsJsonAsync(RegisterUrl, ValidRequest(email), ct);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var user = await response.Content.ReadFromJsonAsync<UserResponse>(ct);
        user!.Id.Should().NotBeEmpty();
        user.Email.Should().Be(email);
        user.DisplayName.Should().Be("Alice");
    }

    [Fact]
    public async Task Register_with_an_email_already_in_use_returns_409_ignoring_case()
    {
        var ct = TestContext.Current.CancellationToken;
        var email = UniqueEmail();
        await _client.PostAsJsonAsync(RegisterUrl, ValidRequest(email), ct);

        var response = await _client.PostAsJsonAsync(RegisterUrl, ValidRequest(email.ToUpperInvariant()), ct);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(ct);
        problem!.Extensions["code"]!.ToString().Should().Be("Auth.EmailAlreadyInUse");
    }

    [Fact]
    public async Task Register_with_invalid_details_returns_400_with_errors_per_field()
    {
        var ct = TestContext.Current.CancellationToken;
        var request = new RegisterRequest("not-an-email", "short", "");

        var response = await _client.PostAsJsonAsync(RegisterUrl, request, ct);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(ct);
        problem!.Errors.Keys.Should().BeEquivalentTo("email", "password", "displayName");
    }

    [Fact]
    public async Task Register_with_a_password_failing_identity_strength_rules_returns_400()
    {
        var ct = TestContext.Current.CancellationToken;
        // Long enough for the validator, but no upper case, digit or symbol: rejected by ASP.NET Core Identity.
        var request = ValidRequest(UniqueEmail()) with { Password = "alllowercase" };

        var response = await _client.PostAsJsonAsync(RegisterUrl, request, ct);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(ct);
        problem!.Errors.Should().ContainKey("password").WhoseValue.Should().NotBeEmpty();
    }

    [Fact]
    public async Task Register_with_an_apostrophe_in_the_email_succeeds()
    {
        var ct = TestContext.Current.CancellationToken;
        var email = $"o'brien-{Guid.NewGuid():N}@example.com";

        var response = await _client.PostAsJsonAsync(RegisterUrl, ValidRequest(email), ct);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Simultaneous_registrations_with_the_same_email_create_only_one_account()
    {
        var ct = TestContext.Current.CancellationToken;
        var email = UniqueEmail();

        var responses = await Task.WhenAll(Enumerable.Range(0, 5)
            .Select(_ => _client.PostAsJsonAsync(RegisterUrl, ValidRequest(email), ct)));

        responses.Select(r => r.StatusCode).Should()
            .ContainSingle(status => status == HttpStatusCode.Created)
            .And.AllSatisfy(status => status.Should().BeOneOf(HttpStatusCode.Created, HttpStatusCode.Conflict));

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var accounts = await db.Users.CountAsync(u => u.NormalizedEmail == email.ToUpperInvariant(), ct);
        accounts.Should().Be(1);
    }
}
