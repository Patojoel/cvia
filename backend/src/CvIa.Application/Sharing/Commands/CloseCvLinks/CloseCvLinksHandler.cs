using CvIa.Application.Shared;
using CvIa.Domain.Sharing;

namespace CvIa.Application.Sharing.Commands.CloseCvLinks;

public sealed class CloseCvLinksHandler(IPublicLinkRepository links) : ICommandHandler<CloseCvLinksCommand, CloseCvLinksResponse>
{
    public async Task<CloseCvLinksResponse> Handle(CloseCvLinksCommand command, CancellationToken cancellationToken)
    {
        foreach (var kind in PublicPageKinds.All)
        {
            if (await links.FindOfPage(command.UserId, kind, tailoredCvId: null, cancellationToken) is { } link)
            {
                await links.Delete(link, cancellationToken);
            }
        }

        return new CloseCvLinksResponse(command.UserId);
    }
}