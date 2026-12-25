namespace GameStore.Repository.Entities;

public class OutboxMessage
{
    public Guid Id { get; set; }

    public string EventType { get; set; } = string.Empty;

    public Guid AggregateId { get; set; }

    public string AggregateType { get; set; } = string.Empty;

    public long Version { get; set; }

    public string Payload { get; set; } = string.Empty;

    public DateTime OccurredAtUtc { get; set; }

    public DateTime? ProcessedAtUtc { get; set; }

    public int RetryCount { get; set; }

    public string Status { get; set; } = OutboxStatuses.Pending;

    public string? Error { get; set; }
}