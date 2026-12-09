using AwesomeAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WeddingPlanner.Domain.Weddings;
using WeddingPlanner.Infrastructure.Identity;
using WeddingPlanner.Infrastructure.Persistence;
using WeddingPlanner.IntegrationTests.Fixtures;

namespace WeddingPlanner.IntegrationTests.Persistence;

/// <summary>Proves the EF Core mapping for weddings works against real SQL Server.</summary>
public class WeddingPersistenceTests(WeddingPlannerApiFactory factory)
{
    private static readonly DateTime UtcNow = new(2026, 12, 9, 10, 30, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Wedding_and_owner_membership_round_trip()
    {
        var ct = TestContext.Current.CancellationToken;
        var userId = await CreateUserAsync(ct);
        var wedding = Wedding.Create("Alex & Sam", new DateOnly(2027, 11, 20), 35_000.50m, userId, UtcNow);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Weddings.Add(wedding);
            await db.SaveChangesAsync(ct);
        }

        // A fresh context, so the wedding is really read from the database, not EF's in-memory tracking.
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var loaded = await db.Weddings
                .Include(w => w.Members)
                .SingleAsync(w => w.Id == wedding.Id, ct);

            loaded.Name.Should().Be("Alex & Sam");
            loaded.WeddingDate.Should().Be(new DateOnly(2027, 11, 20));
            loaded.TotalBudget.Should().Be(35_000.50m);
            loaded.CreatedAtUtc.Should().Be(UtcNow);

            var member = loaded.Members.Should().ContainSingle().Subject;
            member.UserId.Should().Be(userId);
            member.Role.Should().Be(WeddingRole.Owner);
            member.JoinedAtUtc.Should().Be(UtcNow);
        }
    }

    [Fact]
    public async Task Membership_for_a_user_that_does_not_exist_is_rejected_by_the_database()
    {
        var ct = TestContext.Current.CancellationToken;
        var wedding = Wedding.Create("Alex & Sam", null, 0m, creatorUserId: Guid.NewGuid(), UtcNow);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Weddings.Add(wedding);

        var act = () => db.SaveChangesAsync(ct);

        await act.Should().ThrowAsync<DbUpdateException>();
    }

    private async Task<Guid> CreateUserAsync(CancellationToken ct)
    {
        using var scope = factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        // Unique email per test: tests share one database.
        var email = $"{Guid.NewGuid():N}@example.com";
        var user = new ApplicationUser { UserName = email, Email = email, DisplayName = "Test User" };

        ct.ThrowIfCancellationRequested();
        var result = await userManager.CreateAsync(user);
        result.Succeeded.Should().BeTrue(string.Join(", ", result.Errors.Select(e => e.Description)));

        return user.Id;
    }
}
