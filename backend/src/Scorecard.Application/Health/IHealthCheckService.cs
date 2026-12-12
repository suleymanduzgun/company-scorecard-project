namespace Scorecard.Application.Health;

public interface IHealthCheckService
{
    Task<bool> CanConnectDatabaseAsync(CancellationToken cancellationToken);
}
