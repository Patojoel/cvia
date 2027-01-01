using CvIa.Application.JobCatalog.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobCatalog.Errors;

namespace CvIa.Application.JobCatalog.Queries.GetJobSource;

public sealed class GetJobSourceHandler(IGetJobSourceReader reader, ISourceFiguresReader figures, TimeProvider clock) : IQueryHandler<GetJobSourceQuery, JobSourceDetailReadModel>
{
    public async Task<JobSourceDetailReadModel> Handle(GetJobSourceQuery query, CancellationToken cancellationToken)
    {
        var (source, hasTrial, isSiteBlocked) = await reader.Read(query.SourceId, cancellationToken) ?? throw new JobSourceNotFound();
        var robots = source.Robots is { } read && source.ListUrl is { } url
            ? new SourceRobots(url, read.Verdict, read.DelaySeconds, read.CheckedAt)
            : null;
        var readiness = SourceReadiness.Of(source.ListUrl, source.Mode, robots, source.Terms?.Verdict, isSiteBlocked);
        var of = (await figures.Read(
            [source.Id], DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime), cancellationToken))[source.Id];
        return source with
        {
            OpenPostings = of.OpenPostings,
            LastReadOn = of.LastReadOn,
            FailedNights = of.FailedNights,
            FailureReason = of.FailureReason,
            Missing = hasTrial ? readiness.Missing : [.. readiness.Missing, "trial"],
            Refusals = readiness.Refusals,
        };
    }
}