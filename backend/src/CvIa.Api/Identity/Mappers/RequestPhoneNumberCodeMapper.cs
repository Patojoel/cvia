using CvIa.Api.Identity.Requests;
using CvIa.Application.Identity.Commands.RequestPhoneNumberCode;
using CvIa.Application.Shared;
using CvIa.Domain.Identity;

namespace CvIa.Api.Identity.Mappers;

internal static class RequestPhoneNumberCodeMapper
{
    public static RequestPhoneNumberCodeCommand ToCommand(RequestPhoneNumberCodeRequest body, ICurrentUser user, Guid? deviceId) =>
        new(user.UserId, body.CountryCode, body.NationalNumber, IdentityCodes.ParseChannel(body.Channel), deviceId);
}