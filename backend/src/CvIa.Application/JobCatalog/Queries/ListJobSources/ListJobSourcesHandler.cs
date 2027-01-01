using CvIa.Application.JobCatalog.Ports;
using CvIa.Application.Shared;

namespace CvIa.Application.JobCatalog.Queries.ListJobSources;

public sealed class ListJobSourcesHandler(IListJobSourcesReader reader, ISourceFiguresReader figures, TimeProvider clock)
    : IQueryHandler<ListJobSourcesQuery, JobSourcesReadModel>
{
    public async Task<JobSourcesReadModel> Handle(ListJobSourcesQuery query, CancellationToken cancellationToken)
    {
        var page = await reader.Read(query, cancellationToken);
        var found = await figures.Read(
            [.. page.Sources.Select(source => source.Id)], DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime), cancellationToken);
        return page with
        {
            Sources =
            [
                .. page.Sources.Select(source => found[source.Id] is var of
                    ? source with
                    {
                        OpenPostings = of.OpenPostings,
                        LastReadOn = of.LastReadOn,
                        FailedNights = of.FailedNights,
                        FailureReason = of.FailureReason,
                    }
                    : source),
            ],
        };
    }
}