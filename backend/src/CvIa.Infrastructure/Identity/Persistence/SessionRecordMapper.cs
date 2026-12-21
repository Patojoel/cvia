using CvIa.Domain.Identity;

namespace CvIa.Infrastructure.Identity.Persistence;

internal sealed record SessionRecords(
    SessionRecord Session,
    IReadOnlyList<SessionStateRecord> States,
    IReadOnlyList<SessionCompletedStepRecord> CompletedSteps,
    IReadOnlyList<SessionRefreshTokenRecord> Tokens);

internal static class SessionRecordMapper
{
    // Une étape « opened » ou « renewed » se termine dans la même transaction : l'intention et sa fin s'écrivent ensemble.
    private const string Done = "done";

    public static SessionRecords ToSnapshotRecords(SessionSnapshot session) => new(
        new SessionRecord { Id = session.Id, UserId = session.UserId, Version = session.Version },
        [.. session.NewSteps.Select(step => new SessionStateRecord
        {
            Id = step.StateId,
            UserId = session.UserId,
            SessionId = session.Id,
            Step = step.Step,
            RequestedAt = step.At,
        })],
        [.. session.NewSteps.Select(step => new SessionCompletedStepRecord
        {
            StateId = step.StateId,
            UserId = session.UserId,
            SessionId = session.Id,
            Step = step.Step,
            Outcome = Done,
            CompletedAt = step.At,
        })],
        [.. session.NewTokens.Select(token => new SessionRefreshTokenRecord
        {
            StateId = token.StateId,
            UserId = session.UserId,
            SessionId = session.Id,
            TokenHash = token.Hash,
            IssuedAt = token.IssuedAt,
            ExpiresAt = token.ExpiresAt,
        })]);
}