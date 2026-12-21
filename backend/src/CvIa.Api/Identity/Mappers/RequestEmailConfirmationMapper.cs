using CvIa.Api.Identity.Requests;
using CvIa.Application.Identity.Commands.RequestEmailConfirmation;
using CvIa.Application.Shared;

namespace CvIa.Api.Identity.Mappers;

internal static class RequestEmailConfirmationMapper
{
    public static RequestEmailConfirmationCommand ToCommand(RequestEmailConfirmationRequest body, ICurrentUser user) =>
        new(user.UserId, body.Email);
}