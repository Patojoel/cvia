using CvIa.Api.Identity.Requests;
using CvIa.Application.Identity.Commands.AddPhoneNumber;
using CvIa.Application.Shared;

namespace CvIa.Api.Identity.Mappers;

internal static class AddPhoneNumberMapper
{
    public static AddPhoneNumberCommand ToCommand(AddPhoneNumberRequest body, ICurrentUser user, Guid? deviceId) =>
        new(user.UserId, body.PhoneNumber, body.Code, deviceId);
}