using CvIa.Domain.Shared;

namespace CvIa.Domain.Cv;

/// <summary>
/// UC-060 : un CV adapté à une offre, copie complète et indépendante du CV global (R2), écrite par une tâche IA (<see cref="JobId"/>), puis
/// renommée, dupliquée ou supprimée (UC-061). Son statut se déduit : contenu présent = prêt ; tâche échouée = échec ; sinon en génération.
/// Son id vient du front. UC-097 : une traduction est un CV du même genre ; celle du CV global ne vise aucune offre
/// (<see cref="OfferId"/> absent).
/// </summary>
public sealed class TailoredCv : AggregateRoot
{
    private TailoredCv(Guid id, Guid userId, Guid? offerId, Guid? jobId, string title, DateTimeOffset createdAt, TailoredCvContent? content)
        : base(id)
    {
        UserId = userId;
        OfferId = offerId;
        JobId = jobId;
        Title = title;
        CreatedAt = createdAt;
        Content = content;
    }

    private TailoredCv(
        Guid id, Guid userId, Guid? offerId, Guid? jobId, string title, DateTimeOffset createdAt, TailoredCvContent? content, int version)
        : base(id, version)
    {
        UserId = userId;
        OfferId = offerId;
        JobId = jobId;
        Title = title;
        CreatedAt = createdAt;
        Content = content;
    }

    public const int MaxTitle = 60;

    public Guid UserId { get; }

    /// <summary>L'offre visée ; <c>null</c> pour une traduction du CV global (UC-097).</summary>
    public Guid? OfferId { get; }

    /// <summary>La tâche de génération ; <c>null</c> pour une copie (UC-061).</summary>
    public Guid? JobId { get; }

    public string Title { get; private set; }

    public DateTimeOffset CreatedAt { get; }

    public TailoredCvContent? Content { get; private set; }

    /// <summary>Vrai si le contenu a changé pendant ce chargement (à écrire).</summary>
    public bool IsContentChanged => ContentReason is not null;

    /// <summary>UC-065 : pourquoi le contenu a changé ; chaque changement devient une version (<see cref="TailoredCvVersionReasons"/>).</summary>
    public string? ContentReason { get; private set; }

    /// <summary>R9 : le titre par défaut est « Poste · Entreprise ».</summary>
    public static TailoredCv Request(Guid id, Guid userId, Guid offerId, Guid jobId, string title, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(userId, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfEqual(offerId, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfEqual(jobId, Guid.Empty);
        return new TailoredCv(id, userId, offerId, jobId, TitleOf(title), now, null);
    }

    /// <summary>UC-097 : une traduction en cours ; <paramref name="source"/> absent : celle du CV global, titrée <paramref name="title"/>.</summary>
    public static TailoredCv Translate(Guid id, Guid userId, Guid jobId, TailoredCv? source, string title, string language, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(userId, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfEqual(jobId, Guid.Empty);
        return new TailoredCv(id, userId, source?.OfferId, jobId, CvTranslationRules.TitleOf(source?.Title ?? title, language), now, null);
    }

    public static TailoredCv Restore(
        Guid id, Guid userId, Guid? offerId, Guid? jobId, string title, DateTimeOffset createdAt, TailoredCvContent? content, int version) =>
        new(id, userId, offerId, jobId, title, createdAt, content, version);

    /// <summary>La génération a réussi : le contenu, déjà vérifié contre le CV global (R3), est gardé.</summary>
    public void Fill(TailoredCvContent content) => SetContent(content, TailoredCvVersionReasons.Generated);

    /// <summary>UC-064 : le candidat a modifié le document (à la main, ou en gardant une consigne à l'IA). Le score « après » est à recalculer.</summary>
    public void Edit(CvDocument document) =>
        Change(Content is { } content ? document.KeepingLinksOf(content.Document) : document, TailoredCvVersionReasons.Edited);

    /// <summary>UC-065 R3 : revenir à une version en crée une nouvelle, copie de celle-ci.</summary>
    public void Revert(CvDocument document) => Change(document, TailoredCvVersionReasons.Restored);

    /// <summary>UC-067 : les ajouts et changements du CV global recopiés (<see cref="TailoredCvRules.Refresh"/>).</summary>
    public void Refresh(CvDocument global, IReadOnlyList<string>? askedSites = null)
    {
        var content = Content ?? throw new Errors.TailoredCvNotReady();
        Change(TailoredCvRules.Refresh(global, content.Document, content.Source?.Original, askedSites), TailoredCvVersionReasons.Updated);
        Content = Content! with { Source = content.Source is { } source ? source with { Original = global } : null };
    }

    private void Change(CvDocument document, string reason)
    {
        var content = Content ?? throw new Errors.TailoredCvNotReady();
        SetContent(content with { Document = document, ScoreAfter = null }, reason);
    }

    private void SetContent(TailoredCvContent content, string reason)
    {
        Content = content with { Document = CvDocumentRules.Validate(content.Document) };
        ContentReason = reason;
    }

    /// <summary>UC-061 R2 : 60 caractères au plus, jamais vide.</summary>
    public void Rename(string title) => Title = TitleOf(title, rename: true);

    /// <summary>UC-061 R2 : une copie gratuite et indépendante d'un CV prêt.</summary>
    public TailoredCv Duplicate(Guid copyId, DateTimeOffset now)
    {
        var content = Content ?? throw new Errors.TailoredCvNotReady();
        var copy = new TailoredCv(copyId, UserId, OfferId, null, Title, now, null);
        copy.SetContent(content, TailoredCvVersionReasons.Copied);
        return copy;
    }

    private static string TitleOf(string title, bool rename = false)
    {
        var trimmed = title.Trim();
        if (rename && (trimmed.Length == 0 || trimmed.Length > MaxTitle))
        {
            throw new Errors.TailoredCvTitleInvalid();
        }

        return trimmed.Length > MaxTitle ? trimmed[..MaxTitle].TrimEnd() : trimmed;
    }
}

/// <summary>
/// Le contenu d'un CV adapté : le document, sa langue, et le score sur l'offre avant (CV global) et après (CVA-03) ; <c>null</c> : pas encore
/// calculé, ou à recalculer (UC-094 R9, R10).
/// </summary>
public sealed record TailoredCvContent(CvDocument Document, string Language, int? ScoreBefore, int? ScoreAfter)
{
    /// <summary>UC-069 R10 : le CV global d'origine et les changements ; <c>null</c> pour un CV adapté avant cette règle.</summary>
    public TailoredCvSource? Source { get; init; }
}

/// <summary>UC-065 : pourquoi une version existe. Stocké en base : un contrat qui ne se renomme pas.</summary>
public static class TailoredCvVersionReasons
{
    public const string Generated = "generated";
    public const string Copied = "copied";
    public const string Edited = "edited";
    public const string Restored = "restored";
    public const string Updated = "updated";

    /// <summary>UC-065 R2 : les 20 dernières versions sont gardées.</summary>
    public const int Kept = 20;
}

public interface ITailoredCvRepository
{
    Task<TailoredCv?> FindOfOwner(Guid userId, Guid id, CancellationToken cancellationToken);

    /// <summary>Combien ce compte a de CV adaptés, en préparation compris.</summary>
    Task<int> CountOfOwner(Guid userId, CancellationToken cancellationToken);

    Task Save(TailoredCv cv, CancellationToken cancellationToken);

    Task Delete(TailoredCv cv, CancellationToken cancellationToken);

    /// <summary>UC-069 R9 : note une étape terminée ; une étape refaite efface les suivantes. Effacées quand le CV est prêt.</summary>
    Task SaveStep(TailoredCv cv, string step, CancellationToken cancellationToken);

    /// <summary>UC-094 : les deux scores, sans nouvelle version du CV (un enregistrement en cours dans l'éditeur ne doit pas être refusé).</summary>
    Task SaveScores(TailoredCv cv, int? before, int after, CancellationToken cancellationToken);

    /// <summary>UC-065 : le document d'une version gardée, ou <c>null</c>.</summary>
    Task<CvDocument?> FindVersion(Guid userId, Guid tailoredCvId, Guid versionId, CancellationToken cancellationToken);
}