using AwesomeAssertions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WeddingPlanner.Infrastructure.Persistence;

namespace WeddingPlanner.IntegrationTests.Fixtures;

/// <summary>Smoke test proving the fixture itself works: container up, API built, migrations applied.</summary>
public class WeddingPlannerApiFactoryTests(WeddingPlannerApiFactory factory)
{
    [Fact]
    public async Task Database_has_all_migrations_applied()
    {
        var ct = TestContext.Current.CancellationToken;
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var pending = await db.Database.GetPendingMigrationsAsync(ct);
        var applied = await db.Database.GetAppliedMigrationsAsync(ct);

        pending.Should().BeEmpty();
        applied.Should().NotBeEmpty();
    }

    [Fact]
    public void Api_uses_the_test_container_database_not_the_dev_database()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // Compare parts, not raw strings: SqlClient rewrites keywords (e.g. "Server" becomes "Data Source").
        var actual = new SqlConnectionStringBuilder(db.Database.GetConnectionString());
        var expected = new SqlConnectionStringBuilder(factory.DatabaseConnectionString);

        actual.DataSource.Should().Be(expected.DataSource);
        actual.InitialCatalog.Should().Be("WeddingPlannerTests");
    }
}
