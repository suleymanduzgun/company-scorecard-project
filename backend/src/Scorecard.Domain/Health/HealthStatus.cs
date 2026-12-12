namespace Scorecard.Domain.Health;

public sealed record HealthStatus(
    bool IsHealthy,
    string ServiceStatus,
    string DatabaseStatus,
    DateTimeOffset CheckedAtUtc)
{
    public static HealthStatus Healthy(DateTimeOffset checkedAtUtc) =>
        new(true, "ok", "ok", checkedAtUtc);

    public static HealthStatus Unhealthy(DateTimeOffset checkedAtUtc) =>
        new(false, "unhealthy", "unreachable", checkedAtUtc);
}
