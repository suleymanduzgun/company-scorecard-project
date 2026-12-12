using Scorecard.Api.Security;
using Scorecard.Application.Identity;

namespace Scorecard.Api.Endpoints;

public static class OrganizationEndpoints
{
    public static IEndpointRouteBuilder MapOrganizationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/v1/organization", async (
            ManageUsersHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.GetOrganizationAsync(cancellationToken);
            return result.IsSuccess ? Results.Ok(result.Value) : AuthEndpoints.ToProblem(result.Error!);
        })
        .RequireAuthorization(AuthorizationPolicies.OwnerOnly);

        return endpoints;
    }
}
