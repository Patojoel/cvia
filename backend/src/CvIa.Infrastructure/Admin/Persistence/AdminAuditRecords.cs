namespace CvIa.Infrastructure.Admin.Persistence;

internal sealed class AdminAuditEntryRecord
{
    public Guid Id { get; set; }
    public Guid? ActorId { get; set; }
    public string Action { get; set; } = "";
    public string TargetId { get; set; } = "";
    public string? Reason { get; set; }
    public DateTimeOffset OccurredAt { get; set; }
}

internal sealed class AdminAuditChangeRecord
{
    public Guid EntryId { get; set; }
    public string Field { get; set; } = "";
    public string? Before { get; set; }
    public string? After { get; set; }
}