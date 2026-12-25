namespace GameStore.Engine.DTO;

public sealed class SyncHealthDto
{
    public Guid? LastProcessedOutboxId { get; set; }

    public DateTime? LastProcessedOccurredAtUtc { get; set; }

    public Guid? LatestOutboxId { get; set; }

    public DateTime? LatestOccurredAtUtc { get; set; }

    public double? LagSeconds { get; set; }

    public int PendingCount { get; set; }

    public int FailedCount { get; set; }

    public int DeadLetterCount { get; set; }
}