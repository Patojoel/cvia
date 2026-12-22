using CvIa.Api.Identity.Requests;
using CvIa.Application.Identity.Commands.DeleteAccount;
using CvIa.Application.Identity.Commands.RequestAccountDeletionCode;
using CvIa.Application.Shared;
using CvIa.Domain.Identity;

namespace CvIa.Api.Identity.Mappers;

internal static class AccountDeletionMapper
{
    public static RequestAccountDeletionCodeCommand ToCommand(RequestAccountDeletionCodeRequest body, ICurrentUser user, Guid? deviceId) =>
        new(user.UserId, IdentityCodes.ParseChannel(body.Channel), deviceId);

    public static DeleteAccountCommand ToCommand(DeleteAccountRequest body, ICurrentUser user, Guid? deviceId) =>
        new(user.UserId, body.Code, deviceId);
}