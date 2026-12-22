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

    public Guid UserId => Id;

    public CvDocument Document { get; private set; }

    public string Step { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static CvDraft Start(Guid userId, CvDocument document, string step, DateTimeOffset now) =>
        new(userId, CvDocumentRules.Validate(document), ValidStep(step), now);

    public static CvDraft Restore(Guid userId, CvDocument document, string step, DateTimeOffset updatedAt, int version) =>
        new(userId, document, step, updatedAt, version);

    public void Save(CvDocument document, string step, DateTimeOffset now)
    {
        Document = CvDocumentRules.Validate(document);
        Step = ValidStep(step);
        UpdatedAt = now;
    }

    private static string ValidStep(string step) =>
        step is not null && StepPattern().IsMatch(step) ? step : throw new CvDocumentInvalid();

    [GeneratedRegex("^[a-z]{1,20}(\\.[a-zA-Z]{1,20})?$")]
    private static partial Regex StepPattern();
}