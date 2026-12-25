using CvIa.Application.Shared;
using CvIa.Domain.Sharing;

namespace CvIa.Application.Sharing.Commands.ClosePortfolioLink;

public sealed class ClosePortfolioLinkHandler(IPublicLinkRepository links) : ICommandHandler<ClosePortfolioLinkCommand, ClosePortfolioLinkResponse>
{
    public async Task<ClosePortfolioLinkResponse> Handle(ClosePortfolioLinkCommand command, CancellationToken cancellationToken)
    {
        if (await links.FindOfPage(command.UserId, PublicPageKinds.Portfolio, tailoredCvId: null, cancellationToken) is { } link)
        {
            await links.Delete(link, cancellationToken);
        }

        return new ClosePortfolioLinkResponse(command.UserId);
    }
}