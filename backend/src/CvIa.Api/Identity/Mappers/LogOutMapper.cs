using CvIa.Application.Identity.Commands.LogOut;

namespace CvIa.Api.Identity.Mappers;

internal static class LogOutMapper
{
    public static LogOutCommand ToCommand(string? refreshToken) => new(refreshToken);
}