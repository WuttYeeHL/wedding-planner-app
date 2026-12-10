using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using WeddingPlanner.Domain.Events;
using WeddingPlanner.Domain.Weddings;
using WeddingPlanner.Infrastructure.Identity;

namespace WeddingPlanner.Infrastructure.Persistence;

/// <summary>
/// The application's single database context.
/// Uses <see cref="IdentityUserContext{TUser, TKey}"/> (users, claims, logins, tokens) rather than
/// IdentityDbContext, because wedding roles (Owner, Partner, Planner) are per wedding, not global Identity roles.
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityUserContext<ApplicationUser, Guid>(options)
{
    public DbSet<Wedding> Weddings => Set<Wedding>();

    public DbSet<WeddingEvent> Events => Set<WeddingEvent>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Every DateTime is stored as UTC, but SQL Server's datetime2 does not record that, so values read back
        // are "Unspecified" and serialise to JSON without the "Z" suffix. Mark them as UTC on the way out.
        // (Converters are never given nulls, so the same converter also covers DateTime? properties.)
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        configurationBuilder.Properties<DateTime?>().HaveConversion<UtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Identity's own table configuration must run first.
        base.OnModelCreating(builder);

        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
