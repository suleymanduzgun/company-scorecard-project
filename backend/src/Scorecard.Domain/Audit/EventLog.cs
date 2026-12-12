namespace Scorecard.Domain.Audit;

public sealed class EventLog
{
    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; }
    public string EntityType { get; private set; } = string.Empty;
    public Guid EntityId { get; private set; }
    public string EventType { get; private set; } = string.Empty;
    public string Detail { get; private set; } = string.Empty;
    public Guid ActorUserId { get; private set; }
    public DateTimeOffset OccurredAtUtc { get; private set; }

    private EventLog()
    {
    }

    public static EventLog Create(
        Guid organizationId,
        string entityType,
        Guid entityId,
        string eventType,
        string detail,
        Guid actorUserId,
        DateTimeOffset occurredAtUtc) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            OrganizationId = organizationId,
            EntityType = entityType,
            EntityId = entityId,
            EventType = eventType,
            Detail = detail,
            ActorUserId = actorUserId,
            OccurredAtUtc = occurredAtUtc
        };
}
