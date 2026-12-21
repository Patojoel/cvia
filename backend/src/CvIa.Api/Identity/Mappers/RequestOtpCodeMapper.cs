using CvIa.Api.Identity.Requests;
using CvIa.Application.Identity.Commands.RequestOtpCode;
using CvIa.Domain.Identity;

namespace CvIa.Api.Identity.Mappers;

internal static class RequestOtpCodeMapper
{
    public static RequestOtpCodeCommand ToCommand(RequestOtpCodeRequest body, Guid? deviceId) => new(
        body.CountryCode,
        body.NationalNumber,
        IdentityCodes.ParseChannel(body.Channel),
        IdentityCodes.ParseLanguage(body.UiLanguage),
        body.TermsVersion,
        deviceId);
}