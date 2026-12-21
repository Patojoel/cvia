using CvIa.Application.Identity.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Identity;

namespace CvIa.Application.Identity.Commands.LogOut;

/// <summary>UC-006 : termine la session du jeton. Jeton absent, inconnu ou session déjà terminée : aucun refus (R5).</summary>
public sealed class LogOutHandler(
    ISessionRepository sessions,
    IRefreshTokenGenerator refreshTokens,
    IIdGenerator ids,
    TimeProvider clock) : ICommandHandler<LogOutCommand, LogOutResponse>
{
    public async Task<LogOutResponse> Handle(LogOutCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(command.RefreshToken))
        {
            return new LogOutResponse(IsLoggedOut: false);
        }

        var session = await sessions.FindByRefreshTokenHash(refreshTokens.Hash(command.RefreshToken), cancellationToken);
        if (session is null)
        {
            return new LogOutResponse(IsLoggedOut: false);
        }

        var ended = session.LogOut(ids.NewId(), clock.GetUtcNow());
        if (ended)
        {
            await sessions.Save(session, cancellationToken);
        }

        return new LogOutResponse(ended);
    }
}