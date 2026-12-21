namespace CvIa.Infrastructure.Identity.Persistence;

internal sealed class SessionRecord
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public int Version { get; set; }
}

internal sealed class SessionStateRecord
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid SessionId { get; set; }
    public string Step { get; set; } = "";
    public DateTimeOffset RequestedAt { get; set; }
}

internal sealed class SessionCompletedStepRecord
{
    public Guid StateId { get; set; }
    public Guid UserId { get; set; }
    public Guid SessionId { get; set; }
    public string Step { get; set; } = "";
    public string Outcome { get; set; } = "";
    public DateTimeOffset CompletedAt { get; set; }
}

internal sealed class SessionRefreshTokenRecord
{
    public Guid StateId { get; set; }
    public Guid UserId { get; set; }
    public Guid SessionId { get; set; }
    public byte[] TokenHash { get; set; } = [];
    public DateTimeOffset IssuedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
}