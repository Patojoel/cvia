namespace CvIa.Infrastructure.Shared.Outbox;

internal sealed class ProcessedEventRecord
{
    public string Consumer { get; set; } = "";
    public Guid EventId { get; set; }
    public DateTimeOffset ProcessedAt { get; set; }
}