using AwesomeAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using WeddingPlanner.Infrastructure.Identity;

namespace WeddingPlanner.IntegrationTests.Fixtures;

/// <summary>Creates users directly in the database, for tests that need one but are not about sign-up.</summary>
public static class TestUsers
{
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
