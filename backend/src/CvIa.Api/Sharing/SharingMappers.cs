using CvIa.Application.Shared;
using CvIa.Application.Sharing.Commands.SavePublicLink;

namespace CvIa.Api.Sharing;

internal static class SharingMappers
{
    public static SavePublicLinkCommand ToCommand(Guid linkId, SavePublicLinkRequest body, ICurrentUser user) =>
        new(user.UserId, linkId, body.Kind, body.TailoredCvId, body.ShowsPhone);
}