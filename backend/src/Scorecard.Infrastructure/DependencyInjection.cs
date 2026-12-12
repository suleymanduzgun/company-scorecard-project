using Microsoft.Extensions.DependencyInjection;
using Scorecard.Application.Health;
using Scorecard.Infrastructure.Health;

namespace Scorecard.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IHealthCheckService, PostgresHealthCheckService>();
        services.AddScoped<GetHealthHandler>();
        return services;
    }
}
