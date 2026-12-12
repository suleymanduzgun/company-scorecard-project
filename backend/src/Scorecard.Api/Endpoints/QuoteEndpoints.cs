using Scorecard.Api.Security;
using Scorecard.Application.Quotes;

namespace Scorecard.Api.Endpoints;

public static class QuoteEndpoints
{
    public static IEndpointRouteBuilder MapQuoteEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/quotes")
            .RequireAuthorization();

        group.MapGet("/", async (
            string? status,
            Guid? ownerUserId,
            ManageQuotesHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.GetPipelineAsync(status, ownerUserId, cancellationToken);
            return result.IsSuccess ? Results.Ok(result.Value) : AuthEndpoints.ToProblem(result.Error!);
        });

        group.MapGet("/{id:guid}", async (
            Guid id,
            ManageQuotesHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.GetByIdAsync(id, cancellationToken);
            return result.IsSuccess ? Results.Ok(result.Value) : AuthEndpoints.ToProblem(result.Error!);
        });

        group.MapPost("/", async (
            CreateQuoteCommand command,
            ManageQuotesHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.CreateAsync(command, cancellationToken);
            return result.IsSuccess
                ? Results.Created($"/api/v1/quotes/{result.Value!.Id}", result.Value)
                : AuthEndpoints.ToProblem(result.Error!);
        })
        .RequireAuthorization(AuthorizationPolicies.CanManageSales);

        group.MapPost("/{id:guid}/revisions", async (
            Guid id,
            AddRevisionRequest request,
            ManageQuotesHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.AddRevisionAsync(
                new AddQuoteRevisionCommand(id, request.Amount, request.ScopeNote),
                cancellationToken);
            return result.IsSuccess ? Results.Ok(result.Value) : AuthEndpoints.ToProblem(result.Error!);
        })
        .RequireAuthorization(AuthorizationPolicies.CanManageSales);

        group.MapPost("/{id:guid}/status", async (
            Guid id,
            TransitionStatusRequest request,
            ManageQuotesHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.TransitionStatusAsync(
                new TransitionQuoteStatusCommand(id, request.TargetStatus, request.LossReason),
                cancellationToken);
            return result.IsSuccess ? Results.Ok(result.Value) : AuthEndpoints.ToProblem(result.Error!);
        })
        .RequireAuthorization(AuthorizationPolicies.CanManageSales);

        return endpoints;
    }

    public sealed record AddRevisionRequest(decimal Amount, string? ScopeNote);

    public sealed record TransitionStatusRequest(string TargetStatus, string? LossReason);
}
