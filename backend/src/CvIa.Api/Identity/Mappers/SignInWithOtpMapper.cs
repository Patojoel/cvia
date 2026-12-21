using CvIa.Api.Identity.Requests;
using CvIa.Application.Identity.Commands.SignInWithOtp;

namespace CvIa.Api.Identity.Mappers;

internal static class SignInWithOtpMapper
{
    public static SignInWithOtpCommand ToCommand(SignInWithOtpRequest body, Guid? deviceId) =>
        new(body.PhoneNumber, body.Code, body.ReferralCode, deviceId);
}