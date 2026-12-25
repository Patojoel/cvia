using CvIa.Application.Cv.Queries.GetMyGlobalCv;
using CvIa.Application.Cv.Queries.GetMyTailoredCv;
using CvIa.Application.Documents.Queries.GetMyCvDocument;
using CvIa.Application.Documents.Queries.GetMyCvLayout;
using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.Sharing;
using CvIa.Domain.Sharing.Errors;

namespace CvIa.Application.Sharing.Queries.GetPublicFile;

public sealed class GetPublicFileHandler(IPublicPageReader pages, IQueryDispatcher queries) : IQueryHandler<GetPublicFileQuery, CvFileReadModel>
{
    public async Task<CvFileReadModel> Handle(GetPublicFileQuery query, CancellationToken cancellationToken)
    {
        var page = await pages.Open(query.Token, queries, cancellationToken);
        if (page.Kind != PublicPageKinds.Cv)
        {
            // Partager son portfolio n'est pas partager son CV.
            throw new PublicLinkNotFound();
        }

        var language = page.TailoredCvId is { } id
            ? (await queries.Send(new GetMyTailoredCvQuery(page.UserId, id), cancellationToken)).Language
            : CvLanguages.Of((await queries.Send(new GetMyGlobalCvQuery(page.UserId), cancellationToken)).Document, "fr");
        var layout = await queries.Send(new GetMyCvLayoutQuery(page.UserId), cancellationToken);
        return await queries.Send(
            new GetMyCvDocumentQuery(
                page.UserId, CvFileKind.Pdf, layout.Template, layout.Format, layout.ShowPhoto, language ?? "fr", page.TailoredCvId,
                new CvPublicView(page.ShowsPhone)),
            cancellationToken);
    }
}