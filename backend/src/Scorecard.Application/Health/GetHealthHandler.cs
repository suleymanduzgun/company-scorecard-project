using Scorecard.Domain.Health;

namespace Scorecard.Application.Health;

public sealed class GetHealthHandler(
    IHealthCheckService healthCheckService,
    TimeProvider timeProvider)
{
    public static readonly TimeSpan DatabaseCheckTimeout = TimeSpan.FromSeconds(3);

    public async Task<HealthStatus> HandleAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(DatabaseCheckTimeout);

        try
        {
            var canConnect = await healthCheckService.CanConnectDatabaseAsync(timeoutCts.Token);
            return canConnect
                ? HealthStatus.Healthy(now)
                : HealthStatus.Unhealthy(now);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return HealthStatus.Unhealthy(now);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return HealthStatus.Unhealthy(now);
        }
    }
}
