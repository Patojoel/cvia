using CvIa.Application.Identity.Commands.RenewSession;

namespace CvIa.Api.Identity.Mappers;

internal static class RenewSessionMapper
{
    public static RenewSessionCommand ToCommand(string? refreshToken) => new(refreshToken);
}