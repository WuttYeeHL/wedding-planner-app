using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using WeddingPlanner.Application.Auth;

namespace WeddingPlanner.Application;

public static class DependencyInjection
{
    /// <summary>Registers use-case services and every FluentValidation validator in this assembly.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<RegisterRequestValidator>();
        services.AddScoped<AuthService>();

        return services;
    }
}
