namespace CvIa.Domain.Identity;

public sealed record SessionSnapshot(
    Guid Id,
    Guid UserId,
    int Version,
    IReadOnlyList<SessionStep> NewSteps,
    IReadOnlyList<RefreshToken> NewTokens);