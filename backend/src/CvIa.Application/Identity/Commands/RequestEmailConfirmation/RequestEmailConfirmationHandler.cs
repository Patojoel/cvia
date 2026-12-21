using CvIa.Application.Identity.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;

namespace CvIa.Application.Identity.Commands.RequestEmailConfirmation;

/// <summary>
/// UC-008 : l'agrégat refuse (A2, A3), le dépôt dit si l'adresse est vérifiée ailleurs (A4), puis le lien part dans la langue du compte (A7).
/// L'envoi se fait avant la validation : s'il échoue, rien n'est enregistré.
/// </summary>
public sealed class RequestEmailConfirmationHandler(
    IUserRepository users,
    IEmailConfirmationTokenGenerator tokens,
    IEmailConfirmationLinks links,
    IEmailSender sender,
    TimeProvider clock) : ICommandHandler<RequestEmailConfirmationCommand, RequestEmailConfirmationResponse>
{
    public async Task<RequestEmailConfirmationResponse> Handle(RequestEmailConfirmationCommand command, CancellationToken cancellationToken)
    {
        var user = await users.Get(command.UserId, cancellationToken);
        var now = clock.GetUtcNow();
        var token = tokens.New();

        user.RequestEmailConfirmation(command.Email, token.Hash, now);
        var snapshot = user.ToSnapshot();
        var address = snapshot.Email!.Address;
        if (await users.EmailIsTaken(address, cancellationToken))
        {
            throw new EmailTaken();
        }

        await users.Save(user, cancellationToken);
        await sender.Send(new EmailConfirmationMessage(address, links.For(token.Value), user.Language), cancellationToken);
        return new RequestEmailConfirmationResponse(user.Id, address, snapshot.EmailConfirmation!.ExpiresAt);
    }
}