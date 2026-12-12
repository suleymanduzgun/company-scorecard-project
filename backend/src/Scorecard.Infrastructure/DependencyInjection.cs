using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Scorecard.Application.Health;
using Scorecard.Application.Identity;
using Scorecard.Infrastructure.Health;
using Scorecard.Infrastructure.Identity;
using Scorecard.Infrastructure.Persistence;

namespace Scorecard.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddHttpClient(nameof(OAuthProviderClient));
        services.Configure<OAuthOptions>(configuration.GetSection(OAuthOptions.SectionName));

        services.AddDbContext<ScorecardDbContext>(options =>
        {
            var connectionString = configuration.GetConnectionString("Default");
            options.UseNpgsql(connectionString);
        });

        services.AddScoped<IHealthCheckService, PostgresHealthCheckService>();
        services.AddScoped<GetHealthHandler>();

        services.AddSingleton<IPasswordHasher, AspNetPasswordHasher>();
        services.AddScoped<IAuthRepository, EfAuthRepository>();
        services.AddScoped<IOAuthProviderClient, OAuthProviderClient>();

        services.AddScoped<RegisterOrganizationHandler>();
        services.AddScoped<LoginHandler>();
        services.AddScoped<OAuthCallbackHandler>();
        services.AddScoped<CompleteOAuthRegistrationHandler>();
        services.AddScoped<ManageUsersHandler>();

        return services;
    }
}
