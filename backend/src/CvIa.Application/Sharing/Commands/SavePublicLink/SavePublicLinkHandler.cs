using CvIa.Application.Cv.Queries.GetMyGlobalCv;
using CvIa.Application.Cv.Queries.GetMyTailoredCv;
using CvIa.Application.Portfolios.Queries.GetMyPortfolio;
using CvIa.Application.Shared;
using CvIa.Application.Sharing.Ports;
using CvIa.Domain.Cv.Errors;
using CvIa.Domain.Portfolios.Errors;
using CvIa.Domain.Sharing;

namespace CvIa.Application.Sharing.Commands.SavePublicLink;

/// <summary>
/// UC-100 : la page doit exister et être au compte (404), un CV adapté doit être prêt (422). R1 : une page a un seul lien ; le redemander rend
/// le même, avec le nouveau choix pour le téléphone.
/// </summary>
public sealed class SavePublicLinkHandler(IPublicLinkRepository links, IQueryDispatcher queries, IPublicTokens tokens, TimeProvider clock)
    : ICommandHandler<SavePublicLinkCommand, SavePublicLinkResponse>
{
    public async Task<SavePublicLinkResponse> Handle(SavePublicLinkCommand command, CancellationToken cancellationToken)
    {
        var link = await links.FindOfPage(command.UserId, command.Kind, command.TailoredCvId, cancellationToken);
        if (link is null)
        {
            await CheckPage(command, cancellationToken);
            link = PublicLink.Open(command.LinkId, command.UserId, tokens.Next(), command.Kind, command.TailoredCvId, clock.GetUtcNow());
        }

        link.ShowPhone(command.ShowsPhone);
        await links.Save(link, cancellationToken);
        return new SavePublicLinkResponse(link.Id, link.Token, link.ShowsPhone);
    }

    private async Task CheckPage(SavePublicLinkCommand command, CancellationToken cancellationToken)
    {
        // Le portfolio prend le nom, le métier et le contact dans le CV global : il en faut un aussi.
        if (command.TailoredCvId is null)
        {
            await queries.Send(new GetMyGlobalCvQuery(command.UserId), cancellationToken);
        }
        else if ((await queries.Send(new GetMyTailoredCvQuery(command.UserId, command.TailoredCvId.Value), cancellationToken)).Document is null)
        {
            throw new TailoredCvNotReady();
        }

        if (command.Kind == PublicPageKinds.Portfolio
            && (await queries.Send(new GetMyPortfolioQuery(command.UserId), cancellationToken)).Projects.Count == 0)
        {
            throw new PortfolioNotFound();
        }
    }
}