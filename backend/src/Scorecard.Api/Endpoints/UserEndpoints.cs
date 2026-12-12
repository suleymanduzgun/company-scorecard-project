using Scorecard.Api.Security;
using Scorecard.Application.Identity;

namespace Scorecard.Api.Endpoints;

public static class UserEndpoints
{
    public static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/users")
            .RequireAuthorization(AuthorizationPolicies.OwnerOnly);

        group.MapGet("/", async (
            ManageUsersHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.ListUsersAsync(cancellationToken);
            return result.IsSuccess ? Results.Ok(result.Value) : AuthEndpoints.ToProblem(result.Error!);
        });

        group.MapGet("/{id:guid}", async (
            Guid id,
            ManageUsersHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.GetUserByIdAsync(id, cancellationToken);
            return result.IsSuccess ? Results.Ok(result.Value) : AuthEndpoints.ToProblem(result.Error!);
        });

        group.MapPost("/", async (
            AddUserCommand command,
            ManageUsersHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.AddUserAsync(command, cancellationToken);
            return result.IsSuccess
                ? Results.Created($"/api/v1/users/{result.Value!.Id}", result.Value)
                : AuthEndpoints.ToProblem(result.Error!);
        });

        group.MapPatch("/{id:guid}/role", async (
            Guid id,
            UpdateRoleRequest request,
            ManageUsersHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.UpdateUserRoleAsync(
                new UpdateUserRoleCommand(id, request.Role),
                cancellationToken);
            return result.IsSuccess ? Results.Ok(result.Value) : AuthEndpoints.ToProblem(result.Error!);
        });

        return endpoints;
    }

    public sealed record UpdateRoleRequest(string Role);
}
