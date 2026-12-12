using Microsoft.AspNetCore.Mvc;
using Scorecard.Application.Health;

namespace Scorecard.Api.Endpoints;

public static class HealthEndpoints
{
    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/v1/health", async (
            GetHealthHandler handler,
            CancellationToken cancellationToken) =>
        {
            var status = await handler.HandleAsync(cancellationToken);

            if (status.IsHealthy)
            {
                return Results.Ok(new
                {
                    status = status.ServiceStatus,
                    database = status.DatabaseStatus,
                    checkedAtUtc = status.CheckedAtUtc
                });
            }

            return Results.Problem(
                title: "Sistem bağlantısı kurulamadı",
                detail: "Veritabanı şu anda erişilebilir değil.",
                statusCode: StatusCodes.Status503ServiceUnavailable,
                extensions: new Dictionary<string, object?>
                {
                    ["service"] = status.ServiceStatus,
                    ["database"] = status.DatabaseStatus,
                    ["checkedAtUtc"] = status.CheckedAtUtc
                });
        })
        .AllowAnonymous()
        .WithName("GetHealth")
        .Produces(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status503ServiceUnavailable);

        return endpoints;
    }
}
