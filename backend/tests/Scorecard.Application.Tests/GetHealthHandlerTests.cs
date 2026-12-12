using Scorecard.Application.Health;
using Xunit;

namespace Scorecard.Application.Tests;

public sealed class GetHealthHandlerTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 12, 12, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task HandleAsync_WhenDatabaseHealthy_ReturnsHealthy()
    {
        var handler = new GetHealthHandler(
            new StubHealthCheckService(_ => Task.FromResult(true)),
            new FixedTimeProvider(FixedNow));

        var result = await handler.HandleAsync(CancellationToken.None);

        Assert.True(result.IsHealthy);
        Assert.Equal("ok", result.ServiceStatus);
        Assert.Equal("ok", result.DatabaseStatus);
        Assert.Equal(FixedNow, result.CheckedAtUtc);
    }

    [Fact]
    public async Task HandleAsync_WhenDatabaseUnreachableOrTimedOut_ReturnsUnhealthyWithoutLeakingDetails()
    {
        var throwingHandler = new GetHealthHandler(
            new StubHealthCheckService(_ => throw new InvalidOperationException("Host=secret-db;Password=super-secret")),
            new FixedTimeProvider(FixedNow));

        var throwingResult = await throwingHandler.HandleAsync(CancellationToken.None);

        Assert.False(throwingResult.IsHealthy);
        Assert.Equal("unhealthy", throwingResult.ServiceStatus);
        Assert.Equal("unreachable", throwingResult.DatabaseStatus);
        Assert.DoesNotContain("super-secret", throwingResult.ServiceStatus, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("super-secret", throwingResult.DatabaseStatus, StringComparison.OrdinalIgnoreCase);

        var timedOutHandler = new GetHealthHandler(
            new StubHealthCheckService(async ct =>
            {
                await Task.Delay(TimeSpan.FromSeconds(10), ct);
                return true;
            }),
            new FixedTimeProvider(FixedNow));

        var timedOutResult = await timedOutHandler.HandleAsync(CancellationToken.None);

        Assert.False(timedOutResult.IsHealthy);
        Assert.Equal("unhealthy", timedOutResult.ServiceStatus);
        Assert.Equal("unreachable", timedOutResult.DatabaseStatus);
    }

    private sealed class StubHealthCheckService(Func<CancellationToken, Task<bool>> check) : IHealthCheckService
    {
        public Task<bool> CanConnectDatabaseAsync(CancellationToken cancellationToken) => check(cancellationToken);
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
