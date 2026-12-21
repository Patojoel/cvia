using CvIa.Api.Identity.Requests;
using CvIa.Application.Identity.Commands.ConfirmEmail;

namespace CvIa.Api.Identity.Mappers;

internal static class ConfirmEmailMapper
{
    public static ConfirmEmailCommand ToCommand(ConfirmEmailRequest body) => new(body.Token);
}