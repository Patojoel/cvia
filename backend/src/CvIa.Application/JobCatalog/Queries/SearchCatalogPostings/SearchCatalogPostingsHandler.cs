using CvIa.Application.Shared;

namespace CvIa.Application.JobCatalog.Queries.SearchCatalogPostings;

public sealed class SearchCatalogPostingsHandler(ISearchCatalogPostingsReader reader)
    : IQueryHandler<SearchCatalogPostingsQuery, CatalogPostingsReadModel>
{
    public Task<CatalogPostingsReadModel> Handle(SearchCatalogPostingsQuery query, CancellationToken cancellationToken) =>
        reader.Read(query, cancellationToken);
}