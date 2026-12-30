using CvIa.Domain.Cv.Errors;
using CvIa.Domain.Shared;

namespace CvIa.Domain.Cv;

/// <summary>
/// Le CV global d'un candidat, un seul par compte (R1). Il naît des réponses du candidat (UC-038), d'un parcours guidé terminé (UC-031) ou d'un import vérifié (UC-034),
/// puis se modifie à la main (UC-036). Son contenu est toujours dans les bornes de <see cref="CvDocumentRules"/>.
/// </summary>
public sealed class GlobalCv : AggregateRoot
{
    private GlobalCv(Guid id, Guid userId, CvDocument document, DateTimeOffset updatedAt)
        : base(id)
    {
        UserId = userId;
        Document = CvDocumentRules.Validate(document);
        UpdatedAt = updatedAt;
    }

    private GlobalCv(Guid id, Guid userId, CvDocument document, DateTimeOffset updatedAt, int version)
        : base(id, version)
    {
        UserId = userId;
        Document = document;
        UpdatedAt = updatedAt;
    }

    public Guid UserId { get; }

    public CvDocument Document { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static GlobalCv Create(Guid id, Guid userId, CvDocument document, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(userId, Guid.Empty);
        return new GlobalCv(id, userId, document, now);
    }

    /// <summary>UC-038 : le candidat écrit son CV lui-même ; un CV sans nom est refusé (R5).</summary>
    public static GlobalCv CreateByHand(Guid id, Guid userId, CvDocument document, DateTimeOffset now) =>
        string.IsNullOrWhiteSpace(document.Identity?.FullName) ? throw new CvDraftIncomplete() : Create(id, userId, document, now);

    public static GlobalCv Restore(Guid id, Guid userId, CvDocument document, DateTimeOffset updatedAt, int version) =>
        new(id, userId, document, updatedAt, version);

    /// <summary>UC-036 : remplace le contenu par celui que le candidat a modifié.</summary>
    public void Edit(CvDocument document, DateTimeOffset now)
    {
        Document = CvDocumentRules.Validate(document.KeepingLinksOf(Document));
        UpdatedAt = now;
    }

    /// <summary>UC-037 : le candidat supprime son CV global ; il pourra en créer un autre (R1).</summary>
    public void Delete(DateTimeOffset now) => Record(new GlobalCvDeleted(Id, UserId, now));
}