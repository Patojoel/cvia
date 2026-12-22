using CvIa.Domain.Documents.Errors;
using CvIa.Domain.Shared;

namespace CvIa.Domain.Documents;

/// <summary>
/// UC-041, UC-045 : le modèle, le format et l'affichage de la photo choisis par un candidat, mémorisés sur son compte (R3). Son id est
/// celui du compte. Le changer est gratuit.
/// </summary>
public sealed class CvLayout : AggregateRoot
{
    private CvLayout(Guid userId, string template, string format, bool showPhoto, DateTimeOffset updatedAt)
        : base(userId)
    {
        Template = template;
        Format = format;
        ShowPhoto = showPhoto;
        UpdatedAt = updatedAt;
    }

    private CvLayout(Guid userId, string template, string format, bool showPhoto, DateTimeOffset updatedAt, int version)
        : base(userId, version)
    {
        Template = template;
        Format = format;
        ShowPhoto = showPhoto;
        UpdatedAt = updatedAt;
    }

    public Guid UserId => Id;

    public string Template { get; private set; }

    public string Format { get; private set; }

    public bool ShowPhoto { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Un premier choix. <paramref name="offeredTemplates"/> : les modèles réglés pour le pays du compte.</summary>
    public static CvLayout Choose(
        Guid userId, string template, string format, bool showPhoto, IReadOnlyCollection<string> offeredTemplates, DateTimeOffset now)
    {
        Check(template, format, offeredTemplates);
        return new CvLayout(userId, template, format, showPhoto, now);
    }

    public static CvLayout Restore(Guid userId, string template, string format, bool showPhoto, DateTimeOffset updatedAt, int version) =>
        new(userId, template, format, showPhoto, updatedAt, version);

    public void Change(string template, string format, bool showPhoto, IReadOnlyCollection<string> offeredTemplates, DateTimeOffset now)
    {
        Check(template, format, offeredTemplates);
        Template = template;
        Format = format;
        ShowPhoto = showPhoto;
        UpdatedAt = now;
    }

    /// <summary>Un modèle inconnu ou non proposé dans le pays, ou un format inconnu, est refusé.</summary>
    public static void Check(string template, string format, IReadOnlyCollection<string> offeredTemplates)
    {
        if (!CvTemplates.IsKnown(template) || !offeredTemplates.Contains(template))
        {
            throw new CvTemplateNotAvailable();
        }

        if (!CvFormats.IsKnown(format))
        {
            throw new CvFormatUnknown();
        }
    }
}