using CvIa.Application.Shared;
using CvIa.Domain.Sharing;
using CvIa.Domain.Sharing.Errors;

namespace CvIa.Application.Sharing.Commands.ClosePublicLink;

/// <summary>UC-100 R2 : la page cesse de répondre tout de suite ; l'adresse ne servira plus.</summary>
public sealed class ClosePublicLinkHandler(IPublicLinkRepository links) : ICommandHandler<ClosePublicLinkCommand, ClosePublicLinkResponse>
{
    public async Task<ClosePublicLinkResponse> Handle(ClosePublicLinkCommand command, CancellationToken cancellationToken)
    {
        var link = await links.FindOfOwner(command.UserId, command.LinkId, cancellationToken) ?? throw new PublicLinkNotFound();
        await links.Delete(link, cancellationToken);
        return new ClosePublicLinkResponse(link.Id);
    }
}