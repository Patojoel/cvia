namespace CvIa.Application.JobCatalog.Queries.SearchCatalogPostings;

public interface ISearchCatalogPostingsReader
{
    Task<CatalogPostingsReadModel> Read(SearchCatalogPostingsQuery query, CancellationToken cancellationToken);
}