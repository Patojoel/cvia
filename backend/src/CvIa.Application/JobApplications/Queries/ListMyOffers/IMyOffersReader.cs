namespace CvIa.Application.JobApplications.Queries.ListMyOffers;

public interface IMyOffersReader
{
    /// <summary>Les offres non retirées, les dernières arrivées d'abord, <paramref name="limit"/> au plus.</summary>
    Task<IReadOnlyList<MyOfferRow>> List(Guid userId, int limit, CancellationToken cancellationToken);
}

/// <summary>Une offre telle que lue en base ; l'étape s'en déduit.</summary>
public sealed record MyOfferRow(
    Guid Id,
    string Origin,
    Guid? SearchId,
    bool IsOpened,
    string Title,
    string Company,
    string Location,
    string CountryCode,
    bool IsRemote,
    DateOnly? PostedOn,
    DateOnly? Deadline,
    DateTimeOffset AddedAt,
    string Url,
    string? Level,
    string Reason,
    Guid? TailoredCvId,
    Guid? ApplicationId,
    string? LastStep,
    DateTimeOffset? OccursAt,
    int Sends,
    DateTimeOffset? LastSentAt);