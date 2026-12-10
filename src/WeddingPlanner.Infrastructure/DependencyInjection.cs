using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using WeddingPlanner.Application.Auth;
using WeddingPlanner.Application.Events;
using WeddingPlanner.Application.Weddings;
using WeddingPlanner.Infrastructure.Identity;
using WeddingPlanner.Infrastructure.Persistence;
using WeddingPlanner.Infrastructure.Persistence.Repositories;

namespace WeddingPlanner.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "WeddingPlanner";

    /// <summary>
    /// Registers the database context and ASP.NET Core Identity stores.
    /// Called once from the Api's Program.cs so the Api does not need to know Infrastructure details.
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException(
                $"Connection string '{ConnectionStringName}' is missing. " +
                "Set it locally with: dotnet user-secrets set \"ConnectionStrings:WeddingPlanner\" \"<value>\" --project src/WeddingPlanner.Api");

        services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));

        // AddIdentityCore registers UserManager without cookie authentication; the Api uses JWT instead.
        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                // The user name is the email, already validated as an email; the default character list
                // would wrongly reject valid addresses such as o'brien@example.com.
                options.User.AllowedUserNameCharacters = string.Empty;
                options.Password.RequiredLength = UserConstraints.PasswordMinLength;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            })
            .AddEntityFrameworkStores<AppDbContext>();

        services.AddScoped<IIdentityService, IdentityService>();
        services.AddScoped<IWeddingRepository, WeddingRepository>();
        services.AddScoped<IEventRepository, EventRepository>();

        // The real clock. Application code asks for TimeProvider so tests can supply a fixed time.
        // TryAdd: the Api also registers it (for JWT expiry); whichever runs first wins, and both are the same clock.
        services.TryAddSingleton(TimeProvider.System);

        return services;
    }
}
