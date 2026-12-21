using CvIa.Application.Shared;
using CvIa.Domain.Identity;

namespace CvIa.Application.Identity.Commands.ChangeUiLanguage;

/// <summary>UC-007a : la langue choisie devient celle du compte ; la même langue ne change rien et n'est pas une erreur (R3).</summary>
public sealed class ChangeUiLanguageHandler(IUserRepository users) : ICommandHandler<ChangeUiLanguageCommand, ChangeUiLanguageResponse>
{
    public async Task<ChangeUiLanguageResponse> Handle(ChangeUiLanguageCommand command, CancellationToken cancellationToken)
    {
        var user = await users.Get(command.UserId, cancellationToken);
        var isChanged = user.ChangeUiLanguage(command.Language);
        await users.Save(user, cancellationToken);
        return new ChangeUiLanguageResponse(user.Id, user.Language.Code(), isChanged);
    }
}