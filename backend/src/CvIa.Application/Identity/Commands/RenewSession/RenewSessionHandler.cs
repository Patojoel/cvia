using CvIa.Application.Identity.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;
using CvIa.Domain.Shared.Errors;

namespace CvIa.Application.Identity.Commands.RenewSession;

/// <summary>UC-005 : échange le jeton de renouvellement contre un nouvel accès et un nouveau jeton. Ne modifie que la session.</summary>
public sealed class RenewSessionHandler(
    ISessionRepository sessions,
    IRefreshTokenGenerator refreshTokens,
    IAccessTokenIssuer accessTokens,
    IIdGenerator ids,
    TimeProvider clock,
    SessionPolicy policy) : ICommandHandler<RenewSessionCommand, RenewSessionResponse>
{
    public async Task<RenewSessionResponse> Handle(RenewSessionCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(command.RefreshToken))
        {
            throw new SessionInvalid();
        }

        var presented = refreshTokens.Hash(command.RefreshToken);
        var session = await sessions.FindByRefreshTokenHash(presented, cancellationToken)
            ?? throw new SessionInvalid();
        var now = clock.GetUtcNow();
        var next = refreshTokens.New();

        RefreshToken issued;
        try
        {
            issued = session.Renew(presented, ids.NewId(), next.Hash, now, policy);
        }
        catch (DomainError refusal) when (refusal is IRecordedRefusal)
        {
            await sessions.Save(session, cancellationToken);
            throw;
        }

        await sessions.Save(session, cancellationToken);
        var access = accessTokens.Issue(session.UserId, now);
        return new RenewSessionResponse(access.Value, access.ExpiresAt, next.Value, issued.ExpiresAt);
    }
}