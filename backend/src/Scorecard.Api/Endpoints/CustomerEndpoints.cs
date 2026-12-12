using Scorecard.Api.Security;
using Scorecard.Application.Customers;

namespace Scorecard.Api.Endpoints;

public static class CustomerEndpoints
{
    public static IEndpointRouteBuilder MapCustomerEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/customers")
            .RequireAuthorization();

        group.MapGet("/", async (
            ManageCustomersHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.ListAsync(cancellationToken);
            return result.IsSuccess ? Results.Ok(result.Value) : AuthEndpoints.ToProblem(result.Error!);
        });

        group.MapPost("/", async (
            CreateCustomerCommand command,
            ManageCustomersHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.CreateAsync(command, cancellationToken);
            return result.IsSuccess
                ? Results.Created($"/api/v1/customers/{result.Value!.Id}", result.Value)
                : AuthEndpoints.ToProblem(result.Error!);
        })
        .RequireAuthorization(AuthorizationPolicies.CanManageSales);

        group.MapPut("/{id:guid}", async (
            Guid id,
            UpdateCustomerRequest request,
            ManageCustomersHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.UpdateAsync(
                new UpdateCustomerCommand(id, request.Name, request.ContactInfo, request.Tags),
                cancellationToken);
            return result.IsSuccess ? Results.Ok(result.Value) : AuthEndpoints.ToProblem(result.Error!);
        })
        .RequireAuthorization(AuthorizationPolicies.CanManageSales);

        return endpoints;
    }

    public sealed record UpdateCustomerRequest(string Name, string? ContactInfo, string[]? Tags);
}
