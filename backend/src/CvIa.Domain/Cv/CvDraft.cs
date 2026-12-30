using System.Text.RegularExpressions;

using CvIa.Domain.Cv.Errors;
using CvIa.Domain.Shared;

namespace CvIa.Domain.Cv;

/// <summary>
/// UC-031 R2 : le brouillon du parcours guidé (clé : le <c>UserId</c>), gardé à chaque réponse. <see cref="Step"/> est la question atteinte
/// (ex. <c>identity.headline</c>) ; une section passée reste vide (R3). Il disparaît quand le CV global est créé.
/// </summary>
public sealed partial class CvDraft : AggregateRoot
{
    private CvDraft(Guid userId, CvDocument document, string step, DateTimeOffset updatedAt)
        : base(userId)
    {
        Document = document;
        Step = step;
        UpdatedAt = updatedAt;
    }

    private CvDraft(Guid userId, CvDocument document, string step, DateTimeOffset updatedAt, int version)
        : base(userId, version)
    {
        Document = document;
        Step = step;
        UpdatedAt = updatedAt;
    }

    /// <summary>UC-038 : l'identité est connue ; il reste à choisir entre créer son CV et l'importer.</summary>
    public const string AfterIdentity = "identity.next";

    public Guid UserId => Id;

    public CvDocument Document { get; private set; }

    public string Step { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static CvDraft Start(Guid userId, CvDocument document, string step, DateTimeOffset now) =>
        new(userId, CvDocumentRules.Validate(document), ValidStep(step), now);

    /// <summary>UC-038 R12 : le CV est supprimé, son identité attend le prochain.</summary>
    public static CvDraft OfIdentity(Guid userId, CvIdentity identity, DateTimeOffset now) =>
        Start(userId, OnlyContact(identity), AfterIdentity, now);

    public static CvDraft Restore(Guid userId, CvDocument document, string step, DateTimeOffset updatedAt, int version) =>
        new(userId, document, step, updatedAt, version);

    public void Save(CvDocument document, string step, DateTimeOffset now)
    {
        Document = CvDocumentRules.Validate(document.KeepingLinksOf(Document));
        Step = ValidStep(step);
        UpdatedAt = now;
    }

    /// <summary>UC-038 R12 : oublie toutes les réponses, sauf l'identité.</summary>
    public void KeepOnly(CvIdentity identity, DateTimeOffset now) =>
        Save(OnlyContact(identity), AfterIdentity, now);

    /// <summary>Nom, métier, ville, téléphone et e-mail ; la date de naissance, la nationalité et la situation familiale s'effacent.</summary>
    private static CvDocument OnlyContact(CvIdentity identity) =>
        CvDocument.Empty with { Identity = identity with { BirthDate = "", Nationality = "", MaritalStatus = "" }, Links = [] };

    private static string ValidStep(string step) =>
        step is not null && StepPattern().IsMatch(step) ? step : throw new CvDocumentInvalid();

    [GeneratedRegex("^[a-z]{1,20}(\\.[a-zA-Z]{1,20})?$")]
    private static partial Regex StepPattern();
}