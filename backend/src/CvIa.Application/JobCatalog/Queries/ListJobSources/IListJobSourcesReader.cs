namespace CvIa.Application.JobCatalog.Queries.ListJobSources;

public interface IListJobSourcesReader
{
    Task<JobSourcesReadModel> Read(ListJobSourcesQuery query, CancellationToken cancellationToken);
}