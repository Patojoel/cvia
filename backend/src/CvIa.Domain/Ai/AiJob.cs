using CvIa.Domain.Shared;

namespace CvIa.Domain.Ai;

/// <summary>
/// Une tâche IA (backend/CLAUDE.md I.6) : demandée avec ses crédits réservés (<see cref="ReservationId"/>, vide pour une tâche gratuite
/// comme la lecture d'une offre), puis terminée une fois,
/// réussie ou échouée. Son statut se déduit de <see cref="Completion"/>. Clé d'idempotence unique par compte : un rejeu rend la même tâche.
/// </summary>
public sealed class AiJob : AggregateRoot
{
    private AiJob(Guid id, Guid userId, string kind, Guid? reservationId, string idempotencyKey, DateTimeOffset requestedAt, AiJobCompletion? completion, int? version)
        : base(id, version ?? 0)
    {
        UserId = userId;
        Kind = kind;
        ReservationId = reservationId;
        IdempotencyKey = idempotencyKey;
        RequestedAt = requestedAt;
        Completion = completion;
        IsNewJob = version is null;
    }

    public Guid UserId { get; }

    public string Kind { get; }

    /// <summary>La réservation des crédits ; <c>null</c> pour une tâche gratuite (rien à débiter ni à rendre).</summary>
    public Guid? ReservationId { get; }

    public string IdempotencyKey { get; }

    public DateTimeOffset RequestedAt { get; }

    public AiJobCompletion? Completion { get; private set; }

    /// <summary>La fin écrite pendant ce chargement, à insérer.</summary>
    public AiJobCompletion? NewCompletion { get; private set; }

    /// <summary>Vrai si la tâche vient d'être demandée et reste à insérer (la racine n'a pas de colonne <c>version</c> : elle ne change jamais).</summary>
    public bool IsNewJob { get; }

    public AiJobStatus Status => Completion?.Outcome switch
    {
        null => AiJobStatus.Pending,
        AiJobOutcome.Succeeded => AiJobStatus.Succeeded,
        _ => AiJobStatus.Failed,
    };

    public static AiJob Request(Guid id, Guid userId, string kind, Guid? reservationId, string idempotencyKey, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(userId, Guid.Empty);
        if (reservationId == Guid.Empty)
        {
            throw new ArgumentOutOfRangeException(nameof(reservationId));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(kind);
        ArgumentException.ThrowIfNullOrWhiteSpace(idempotencyKey);
        return new AiJob(id, userId, kind, reservationId, idempotencyKey, now, completion: null, version: null);
    }

    public static AiJob Restore(Guid id, Guid userId, string kind, Guid? reservationId, string idempotencyKey, DateTimeOffset requestedAt, AiJobCompletion? completion) =>
        new(id, userId, kind, reservationId, idempotencyKey, requestedAt, completion, version: 0);

    /// <summary>La tâche a réussi. Déjà terminée : rien, et <c>false</c> (une tâche se rejoue sans double effet).</summary>
    public bool Succeed(DateTimeOffset now) => Complete(new AiJobCompletion(AiJobOutcome.Succeeded, ErrorCode: null, now));

    /// <summary>La tâche a échoué avec <paramref name="errorCode"/> (code stable, sans donnée personnelle). Déjà terminée : rien, et <c>false</c>.</summary>
    public bool Fail(string errorCode, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(errorCode);
        return Complete(new AiJobCompletion(AiJobOutcome.Failed, errorCode, now));
    }

    private bool Complete(AiJobCompletion completion)
    {
        if (Completion is not null)
        {
            return false;
        }

        Completion = completion;
        NewCompletion = completion;
        return true;
    }
}

public enum AiJobStatus
{
    Pending,
    Succeeded,
    Failed,
}

public enum AiJobOutcome
{
    Succeeded,
    Failed,
}

public sealed record AiJobCompletion(AiJobOutcome Outcome, string? ErrorCode, DateTimeOffset CompletedAt);

/// <summary>Le fichier ou le texte qu'une tâche lit ; effacé à la fin de la tâche.</summary>
public sealed record AiJobInput(string ContentType, byte[] Content);

/// <summary>Les genres de tâche : un contrat stocké en base, qui ne se renomme pas.</summary>
public static class AiJobKinds
{
    public const string CvImport = "cv.import";
    public const string CvCompose = "cv.compose";
    public const string PhotoRetouch = "photo.retouch";
    public const string CvImprove = "cv.improve";
    public const string OfferRead = "offer.read";
    public const string CvTailor = "cv.tailor";
    public const string OfferCompare = "offer.compare";
    public const string CvScoreGlobal = "cv.score_global";
    public const string CvScoreTailored = "cv.score_tailored";
    public const string CvLetter = "cv.letter";
    public const string CvComposeTailor = "cv.compose_tailor";
    public const string OffersSearch = "offers.search";
    public const string OffersRank = "offers.rank";
    public const string CvTranslate = "cv.translate";
    public const string ApplicationMessage = "application.message";
    public const string PortfolioDescribe = "portfolio.describe";
    public const string SourceTrial = "source.trial";

    /// <summary>Les tâches qui attendent longtemps un autre service : elles ont leur propre file et ne retardent pas les autres.</summary>
    public static readonly IReadOnlyList<string> Slow = [OffersSearch];
}