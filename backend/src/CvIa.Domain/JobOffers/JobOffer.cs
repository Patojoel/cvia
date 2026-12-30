using CvIa.Domain.Cv;
using CvIa.Domain.Shared;

namespace CvIa.Domain.JobOffers;

/// <summary>
/// Une offre d'emploi donnée par un candidat (UC-050 à UC-052), lue par une tâche IA (<see cref="JobId"/>), puis vérifiée (UC-053).
/// Son statut se déduit : fiche présente = prête ; tâche échouée = échec ; sinon en lecture. Son id vient du front.
/// </summary>
public sealed class JobOffer : AggregateRoot
{
    private JobOffer(Guid id, Guid userId, JobOfferSource source, Guid? jobId, DateTimeOffset createdAt, JobOfferSheet? sheet)
        : base(id)
    {
        UserId = userId;
        Source = source;
        JobId = jobId;
        CreatedAt = createdAt;
        Sheet = sheet;
    }

    private JobOffer(Guid id, Guid userId, JobOfferSource source, Guid? jobId, DateTimeOffset createdAt, JobOfferSheet? sheet, int version)
        : base(id, version)
    {
        UserId = userId;
        Source = source;
        JobId = jobId;
        CreatedAt = createdAt;
        Sheet = sheet;
    }

    public Guid UserId { get; }

    public JobOfferSource Source { get; }

    /// <summary>La tâche de lecture ; <c>null</c> quand un lien déjà lu est réutilisé (UC-052 R5).</summary>
    public Guid? JobId { get; }

    public DateTimeOffset CreatedAt { get; }

    public JobOfferSheet? Sheet { get; private set; }

    /// <summary>Vrai si la fiche a changé pendant ce chargement (à écrire).</summary>
    public bool IsSheetChanged { get; private set; }

    /// <summary>Une offre en lecture ; <paramref name="sheet"/> est déjà là quand un lien déjà lu est réutilisé (UC-052 R5).</summary>
    public static JobOffer Submit(Guid id, Guid userId, JobOfferSource source, Guid? jobId, DateTimeOffset now, JobOfferSheet? sheet = null)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(userId, Guid.Empty);
        if (jobId == Guid.Empty || (jobId is null && sheet is null))
        {
            throw new ArgumentOutOfRangeException(nameof(jobId));
        }

        var offer = new JobOffer(id, userId, source, jobId, now, sheet is null ? null : JobOfferSheetRules.Validate(sheet));
        offer.IsSheetChanged = sheet is not null;
        return offer;
    }

    public static JobOffer Restore(Guid id, Guid userId, JobOfferSource source, Guid? jobId, DateTimeOffset createdAt, JobOfferSheet? sheet, int version) =>
        new(id, userId, source, jobId, createdAt, sheet, version);

    /// <summary>
    /// La lecture a réussi (ou le candidat corrige la fiche, UC-053) : la fiche est validée puis gardée, avec les sites qu'elle demande
    /// (UC-108 R5). Cherchés ici une fois pour toutes : une lecture, parfois publique, ne refait jamais cette recherche.
    /// </summary>
    public void Fill(JobOfferSheet sheet)
    {
        var valid = JobOfferSheetRules.Validate(sheet);
        Sheet = valid with { AskedSites = CvLinkSites.Only(valid.AskedSites.Concat(CvLinkSites.AskedBy(JobOfferSheetRules.TextOf(valid)))) };
        IsSheetChanged = true;
    }

    /// <summary>UC-053 : seule une offre déjà lue se corrige. Le contact (UC-090) et les sites demandés (UC-108), lus dans l'annonce, ne sont pas dans la correction : ils restent.</summary>
    public void Correct(JobOfferSheet sheet)
    {
        if (Sheet is null)
        {
            throw new Errors.JobOfferNotReady();
        }

        Fill(sheet with { Contact = Sheet.Contact, AskedSites = Sheet.AskedSites });
    }
}

/// <summary>D'où vient l'offre : un contrat stocké en base.</summary>
public enum JobOfferSource
{
    Text,
    Image,
    Link,

    /// <summary>UC-096 : ouverte depuis une recherche d'offres.</summary>
    Search,
}