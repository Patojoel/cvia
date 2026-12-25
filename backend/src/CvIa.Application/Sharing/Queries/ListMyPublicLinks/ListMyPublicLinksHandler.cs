using CvIa.Application.Shared;

namespace CvIa.Application.Sharing.Queries.ListMyPublicLinks;

public sealed class ListMyPublicLinksHandler(IMyPublicLinksReader reader) : IQueryHandler<ListMyPublicLinksQuery, IReadOnlyList<PublicLinkReadModel>>
{
    public Task<IReadOnlyList<PublicLinkReadModel>> Handle(ListMyPublicLinksQuery query, CancellationToken cancellationToken) =>
        reader.List(query.UserId, cancellationToken);
}