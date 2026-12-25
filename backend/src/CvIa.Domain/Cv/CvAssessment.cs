using CvIa.Domain.Shared;

namespace CvIa.Domain.Cv;

/// <summary>Un résultat et l'empreinte de ce qui a été noté.</summary>
public sealed record Assessed<T>(string SourceHash, T Value);

/// <summary>
/// UC-094, UC-095 : le score d'un CV (adapté : <see cref="TailoredCvScore"/>, global : <see cref="CvQuality"/>), identifié par ce CV et calculé par une
/// tâche IA gratuite. <see cref="SourceHash"/> : ce qui est demandé ; <see cref="Result"/> : le dernier calcul réussi, gardé pendant le suivant.
/// </summary>
public sealed class CvAssessment<T> : AggregateRoot
    where T : class
{
    public CvAssessment(Guid cvId, Guid userId)
        : base(cvId)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(userId, Guid.Empty);
        UserId = userId;
    }

    public CvAssessment(Guid cvId, Guid userId, Guid? jobId, string sourceHash, DateTimeOffset requestedAt, Assessed<T>? result, int version)
        : base(cvId, version)
    {
        UserId = userId;
        JobId = jobId;
        SourceHash = sourceHash;
        RequestedAt = requestedAt;
        Result = result;
    }

    public Guid UserId { get; }

    /// <summary><c>null</c> : calculé dans la tâche d'adaptation, sans tâche à lui.</summary>
    public Guid? JobId { get; private set; }

    public string SourceHash { get; private set; } = "";

    public DateTimeOffset RequestedAt { get; private set; }

    public Assessed<T>? Result { get; private set; }

    /// <summary>Le CV et l'offre du moment ont déjà leur score.</summary>
    public bool IsReadyFor(string sourceHash) => Result?.SourceHash == sourceHash;

    public void Request(Guid jobId, string sourceHash, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(jobId, Guid.Empty);
        ArgumentException.ThrowIfNullOrEmpty(sourceHash);
        JobId = jobId;
        SourceHash = sourceHash;
        RequestedAt = now;
    }

    public void Fill(string sourceHash, T value, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrEmpty(sourceHash);
        if (RequestedAt == default)
        {
            (SourceHash, RequestedAt) = (sourceHash, now);
        }

        Result = new Assessed<T>(sourceHash, value);
    }
}

/// <summary>UC-094 R7 : le score du CV global et celui du CV adapté, sur la même grille.</summary>
public sealed record TailoredCvScore(OfferScore? Before, OfferScore After);

/// <summary>Chaque score est un appel IA gratuit : une limite par compte sur 24 heures.</summary>
public static class CvAssessmentRules
{
    public const int DailyLimit = 20;

    public static readonly TimeSpan DailyWindow = TimeSpan.FromHours(24);

    public static void CheckDailyLimit(int assessmentsInWindow)
    {
        if (assessmentsInWindow >= DailyLimit)
        {
            throw new Errors.CvScoreDailyLimit();
        }
    }
}

public interface ICvAssessmentRepository<T>
    where T : class
{
    Task<CvAssessment<T>?> FindOfOwner(Guid userId, Guid cvId, CancellationToken cancellationToken);

    Task Save(CvAssessment<T> assessment, CancellationToken cancellationToken);
}

/// <summary>UC-094 R1 : la grille d'une offre, gardée avec l'empreinte de la fiche dont elle vient.</summary>
public interface IOfferGridRepository
{
    Task<Assessed<OfferGrid>?> FindOfOwner(Guid userId, Guid offerId, CancellationToken cancellationToken);

    Task Save(Guid userId, Guid offerId, Assessed<OfferGrid> grid, DateTimeOffset now, CancellationToken cancellationToken);
}