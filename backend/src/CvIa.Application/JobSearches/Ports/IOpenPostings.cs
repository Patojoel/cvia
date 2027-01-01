using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobOffers;
using CvIa.Domain.JobSearches;

namespace CvIa.Application.JobSearches.Ports;

/// <summary>Le nombre d'annonces qui correspondent, et parmi elles celles réservées aux citoyens ou résidents.</summary>
public sealed record OpenPostingsTotals(int Offers, int ResidentsOnly);

/// <summary>
/// UC-121 : une annonce de notre base que le compte n'a pas encore. <see cref="Url"/> : gardée, jamais montrée (UC-113 R8).
/// <see cref="Fingerprints"/> : toutes les siennes, pour la compter comme obtenue.
/// </summary>
public sealed record OpenPosting(
    Guid Id,
    DateOnly? PostedOn,
    bool IsResidentsOnly,
    bool IsRemote,
    JobOfferSheet Sheet,
    string Body,
    string? Salary,
    string? Email,
    string? Phone,
    string? Url,
    IReadOnlyList<string> Fingerprints)
{
    /// <summary>Vide sans employeur.</summary>
    public PostingCopyMarks? Copies { get; init; }
}

/// <summary>Les annonces ouvertes de notre base qu'un compte n'a pas encore obtenues. Le compte et la liste ont les mêmes conditions.</summary>
public interface IOpenPostings
{
    Task<IReadOnlyList<string>> ReadyCountries(CancellationToken cancellationToken);

    Task<OpenPostingsTotals> Count(Guid userId, OpenPostingsCriteria criteria, CancellationToken cancellationToken);

    /// <summary>Les plus récentes d'abord, celles sans date à la fin, <paramref name="take"/> au plus.</summary>
    Task<IReadOnlyList<OpenPosting>> List(Guid userId, OpenPostingsCriteria criteria, int take, CancellationToken cancellationToken);

    /// <summary>Les mêmes, dans le même ordre, sans lire leur texte.</summary>
    Task<IReadOnlyList<Guid>> Ids(Guid userId, OpenPostingsCriteria criteria, int take, CancellationToken cancellationToken);
}