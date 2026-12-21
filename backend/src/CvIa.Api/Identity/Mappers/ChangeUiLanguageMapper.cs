using CvIa.Api.Identity.Requests;
using CvIa.Application.Identity.Commands.ChangeUiLanguage;
using CvIa.Application.Shared;
using CvIa.Domain.Identity;

namespace CvIa.Api.Identity.Mappers;

internal static class ChangeUiLanguageMapper
{
    public static ChangeUiLanguageCommand ToCommand(ChangeUiLanguageRequest body, ICurrentUser user) =>
        new(user.UserId, IdentityCodes.ParseLanguage(body.UiLanguage));
}