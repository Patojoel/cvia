using CvIa.Application.Cv.Queries.GetMyGlobalCv;
using CvIa.Application.Cv.Queries.GetMyTailoredCv;
using CvIa.Application.Cv.Queries.HasCvPhoto;
using CvIa.Application.Documents.Queries.GetMyCvLayout;
using CvIa.Application.Documents.Queries.GetMyCvStyle;
using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.Documents;
using CvIa.Domain.Sharing;
using CvIa.Domain.Sharing.Errors;

namespace CvIa.Application.Sharing.Queries.GetPublicPage;

/// <summary>UC-100 : la page du jeton, sans les informations privées (R3). Le visiteur voit la version du moment, pas une copie figée.</summary>
public sealed class GetPublicPageHandler(IPublicPageReader pages, IQueryDispatcher queries) : IQueryHandler<GetPublicPageQuery, PublicPageReadModel>
{
    public async Task<PublicPageReadModel> Handle(GetPublicPageQuery query, CancellationToken cancellationToken)
    {
        var page = await pages.Open(query.Token, queries, cancellationToken);
        var (document, language) = await Document(page, cancellationToken);
        var layout = await queries.Send(new GetMyCvLayoutQuery(page.UserId), cancellationToken);
        var hasPhoto = CvFormats.Apply(document, layout.Format, layout.ShowPhoto, hasPhoto: true).ShowsPhoto
            && await queries.Send(new HasCvPhotoQuery(page.UserId), cancellationToken);
        var style = await queries.Send(new GetMyCvStyleQuery(page.UserId), cancellationToken);
        return new PublicPageReadModel(
            PublicPageKinds.Cv, language, hasPhoto,
            new PublicCvReadModel(CvPrivacy.ForPublic(document, page.ShowsPhone), layout.Template, layout.Format, style));
    }

    private async Task<(CvDocument Document, string Language)> Document(PublicPageRow page, CancellationToken cancellationToken)
    {
        if (page.TailoredCvId is { } tailoredCvId)
        {
            var tailored = await queries.Send(new GetMyTailoredCvQuery(page.UserId, tailoredCvId), cancellationToken);
            return (tailored.Document ?? throw new PublicLinkNotFound(), tailored.Language ?? "fr");
        }

        var document = (await queries.Send(new GetMyGlobalCvQuery(page.UserId), cancellationToken)).Document;
        return (document, CvLanguages.Of(document, "fr"));
    }
}