using CvIa.Api.Admin.Requests;
using CvIa.Application.Ai.Commands.ActivatePromptVersion;
using CvIa.Application.Shared;

namespace CvIa.Api.Admin.Mappers;

internal static class ActivatePromptVersionMapper
{
    public static ActivatePromptVersionCommand ToCommand(string prompt, ActivatePromptVersionRequest body, ICurrentUser user) =>
        new(user.UserId, prompt, body.ActiveVersion, body.Version);
}