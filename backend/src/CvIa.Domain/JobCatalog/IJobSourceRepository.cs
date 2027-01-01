namespace CvIa.Domain.JobCatalog;

public interface IJobSourceRepository
{
    Task<IReadOnlySet<string>> SiteKeys(string countryCode, CancellationToken cancellationToken);

    /// <summary>La source, son étape en cours et ce qui a été contrôlé. <c>JobSourceNotFound</c> si elle n'existe pas.</summary>
    Task<JobSource> Get(Guid id, CancellationToken cancellationToken);

    Task<Guid?> FindId(string countryCode, string siteKey, CancellationToken cancellationToken);

    Task Save(JobSource source, CancellationToken cancellationToken);

    Task Add(IReadOnlyList<JobSource> sources, CancellationToken cancellationToken);
}