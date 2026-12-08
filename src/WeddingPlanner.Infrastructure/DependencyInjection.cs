using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WeddingPlanner.Application.Auth;
using WeddingPlanner.Infrastructure.Identity;
using WeddingPlanner.Infrastructure.Persistence;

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

        return services;
    }
}
