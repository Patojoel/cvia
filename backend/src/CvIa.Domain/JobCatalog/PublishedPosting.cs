using CvIa.Domain.JobCatalog.Errors;
using CvIa.Domain.Shared;

namespace CvIa.Domain.JobCatalog;

/// <summary>UC-119 R14 : une annonce de la base, telle que l'administrateur la retire.</summary>
public sealed class PublishedPosting(Guid id, string fingerprint, string title) : AggregateRoot(id, version: 0)
{
    /// <summary>
    /// Pendant ce temps, la même annonce ne rentre par aucun site. Après, c'est un autre recrutement : un employeur reprend souvent le
    /// même intitulé. Les pages qui la portaient, elles, ne sont plus jamais relues.
    /// </summary>
    public const int RemovalDays = 90;

    /// <summary>L'empreinte du poste qu'elle décrit aujourd'hui, pas celles des postes qu'elle a imités avant.</summary>
    public string Fingerprint => fingerprint;

    public void Remove(string? reason, Guid actorId, DateTimeOffset at)
    {
        // La raison va au journal : sans le contact que l'administrateur y aurait recopié.
        var written = PostingText.Scrub(SourceText.Clean(reason, JobSource.MaxReasonLength) ?? "");
        var clean = SourceText.Clean(written, JobSource.MaxReasonLength) ?? throw new JobSourceReasonRequired();
        Record(new CatalogPostingRemoved(Id, actorId, title, clean, at));
    }
}