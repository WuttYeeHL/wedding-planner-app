using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.MsSql;
using WeddingPlanner.Infrastructure;
using WeddingPlanner.Infrastructure.Persistence;

namespace WeddingPlanner.IntegrationTests.Fixtures;

/// <summary>
/// Runs the real API in memory against a throwaway SQL Server container.
/// Registered as an assembly fixture, so one container is shared by every test in the run.
/// Tests share the database: each test must create its own data (e.g. a unique email) and must not
/// assume the database is empty.
/// </summary>
public class WeddingPlannerApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    // Same image as docker-compose.yml, so local runs reuse the already-pulled image.
    private const string SqlServerImage = "mcr.microsoft.com/mssql/server:2022-latest";

    private readonly MsSqlContainer _sqlContainer = new MsSqlBuilder(SqlServerImage).Build();

    // The container's connection string points at the "master" system database; use our own database instead.
    // MigrateAsync creates it on first run.
    public string DatabaseConnectionString => new SqlConnectionStringBuilder(_sqlContainer.GetConnectionString())
    {
        InitialCatalog = "WeddingPlannerTests",
    }.ConnectionString;

    // A fresh random key per test run; user-secrets are not loaded in the "Testing" environment.
    public string JwtSigningKey { get; } = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

    public async ValueTask InitializeAsync()
    {
        await _sqlContainer.StartAsync();

        // Accessing Services starts the in-memory API; then bring the schema up to date.
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // "Testing" (not "Development") so local user-secrets are not loaded and cannot point tests at the dev database.
        builder.UseEnvironment("Testing");
        builder.UseSetting($"ConnectionStrings:{DependencyInjection.ConnectionStringName}", DatabaseConnectionString);
        builder.UseSetting("Jwt:SigningKey", JwtSigningKey);
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _sqlContainer.DisposeAsync();
        GC.SuppressFinalize(this);
    }
}
