using CvIa.Domain.Shared;

namespace CvIa.Domain.Cv;

/// <summary>
/// UC-062 : la lettre de motivation d'un CV adapté, une seule par CV (R4) : son id est celui du CV adapté. Écrite par une tâche IA
/// (<see cref="JobId"/>, la dernière demandée), puis modifiable à la main (R6). Son statut se déduit : tâche en cours = en écriture ;
/// texte présent = prête ; sinon échec. Chaque changement de texte devient une version (UC-065, question 4).
/// </summary>
public sealed class CoverLetter : AggregateRoot
{
    private CoverLetter(
        Guid tailoredCvId, Guid userId, Guid jobId, string tone, string? body, DateTimeOffset updatedAt, int? version)
        : base(tailoredCvId, version ?? 0)
    {
        UserId = userId;
        JobId = jobId;
        Tone = tone;
        Body = body;
        UpdatedAt = updatedAt;
        IsNewLetter = version is null;
    }

    public Guid UserId { get; }

    /// <summary>La dernière tâche d'écriture demandée.</summary>
    public Guid JobId { get; private set; }

    /// <summary>R5 : la langue est celle du CV adapté, lue avec lui.</summary>
    public string Tone { get; private set; }

    /// <summary>Le texte (sans l'en-tête, composé à l'affichage, R7) ; <c>null</c> tant que la première écriture n'a pas abouti.</summary>
    public string? Body { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public bool IsNewLetter { get; }

    /// <summary>Pourquoi le texte a changé pendant ce chargement (<see cref="TailoredCvVersionReasons"/>), à écrire en version.</summary>
    public string? BodyReason { get; private set; }

    public static CoverLetter Request(Guid tailoredCvId, Guid userId, Guid jobId, string tone, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(userId, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfEqual(jobId, Guid.Empty);
        return new CoverLetter(tailoredCvId, userId, jobId, CoverLetterRules.Tone(tone), body: null, now, version: null);
    }

    public static CoverLetter Restore(
        Guid tailoredCvId, Guid userId, Guid jobId, string tone, string? body, DateTimeOffset updatedAt, int version) =>
        new(tailoredCvId, userId, jobId, tone, body, updatedAt, version);

    /// <summary>R4 : une nouvelle écriture (autre ton) ; le texte actuel reste jusqu'à ce qu'elle aboutisse.</summary>
    public void Rewrite(Guid jobId, string tone, DateTimeOffset now)
    {
        JobId = jobId;
        Tone = CoverLetterRules.Tone(tone);
        UpdatedAt = now;
    }

    /// <summary>La tâche a écrit le texte, déjà vérifié (<see cref="CoverLetterRules.Check"/>).</summary>
    public void Fill(string body, DateTimeOffset now) => SetBody(body, TailoredCvVersionReasons.Generated, now);

    /// <summary>R6 : le candidat a retouché le texte, gratuitement.</summary>
    public void Edit(string body, DateTimeOffset now)
    {
        _ = Body ?? throw new Errors.CoverLetterNotReady();
        SetBody(CoverLetterRules.Edited(body), TailoredCvVersionReasons.Edited, now);
    }

    /// <summary>UC-065 R3 : revenir à une version de la lettre en crée une nouvelle.</summary>
    public void Revert(string body, string tone, DateTimeOffset now)
    {
        Tone = CoverLetterRules.Tone(tone);
        SetBody(body, TailoredCvVersionReasons.Restored, now);
    }

    private void SetBody(string body, string reason, DateTimeOffset now)
    {
        Body = body;
        BodyReason = reason;
        UpdatedAt = now;
    }
}

public interface ICoverLetterRepository
{
    Task<CoverLetter?> FindOfOwner(Guid userId, Guid tailoredCvId, CancellationToken cancellationToken);

    Task Save(CoverLetter letter, CancellationToken cancellationToken);

    /// <summary>UC-065 : une version gardée de la lettre, ou <c>null</c>.</summary>
    Task<CoverLetterVersion?> FindVersion(Guid userId, Guid tailoredCvId, Guid versionId, CancellationToken cancellationToken);
}

/// <summary>Le texte et le ton d'une version de lettre.</summary>
public sealed record CoverLetterVersion(string Body, string Tone);