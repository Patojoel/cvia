using CvIa.Application.JobCatalog.Night;
using CvIa.Domain.JobCatalog;

namespace CvIa.Application.JobCatalog.Ports;

/// <summary>Une source active à lire cette nuit, avec la révision de son accès. <c>Position</c> : le rang de son pays (UC-120 R1).</summary>
public sealed record NightSource(
    Guid Id,
    string CountryCode,
    short Position,
    string ListUrl,
    string Mode,
    string? Platform,
    string? LinkFilter,
    string? RequestBody,
    int Revision);

/// <summary>
/// Une page à lire. <c>PreviousContentHash</c> : le texte de la dernière lecture réussie, à ne pas repayer. <c>CarriesPosting</c> : son
/// annonce est dans la base.
/// </summary>
public sealed record PendingPage(
    Guid Id, string Url, string ListHash, DateOnly? ListedOn, DateOnly FirstSeenOn, string? PreviousContentHash, bool CarriesPosting);

/// <summary>Une lecture de cette nuit qui n'est pas finie.</summary>
public sealed record OpenReading(Guid Id, Guid SourceId);

/// <summary>Une annonce sans métier. <c>SourceId</c> : la source d'où elle vient.</summary>
public sealed record UntradedPosting(Guid Id, string Title, Guid SourceId);

/// <summary>
/// Une page qui porte une annonce et n'est plus dans la liste. <c>IsRefused</c> : le site l'a déjà refusée, elle ne se redemande pas.
/// </summary>
public sealed record MissingPage(Guid Id, string Url, bool IsRefused);

/// <summary>Une annonce qui a peut-être sa traduction dans la base.</summary>
public sealed record LikePosting(Guid Id, PostingFace Face);

public sealed record FailingSource(Guid Id, int FailedNights);

/// <summary>Ce que la nuit lit dans notre base. Des données publiques, sans propriétaire.</summary>
public interface INightWork
{
    /// <summary>Les sources actives, dans l'ordre des pays.</summary>
    Task<IReadOnlyList<NightSource>> ActiveSources(CancellationToken cancellationToken);

    /// <summary>
    /// Les pages qui restent à lire, de la plus récente à la plus ancienne : celles de la liste de cette nuit, et celles qui en sont
    /// sorties sans avoir jamais été lues. <paramref name="after"/> : la dernière page déjà prise.
    /// </summary>
    Task<IReadOnlyList<PendingPage>> PendingPages(
        Guid sourceId, DateOnly night, PendingPage? after, int take, CancellationToken cancellationToken);

    Task<int> CountPendingPages(Guid sourceId, DateOnly night, CancellationToken cancellationToken);

    /// <summary>La première nuit où une page de la source a été vue ; <c>null</c> sans page.</summary>
    Task<DateOnly?> FirstSeenOn(Guid sourceId, CancellationToken cancellationToken);

    /// <summary>
    /// UC-120 R2 : la lecture d'avant s'est arrêtée sur une page refusée, et cette nuit aucune page n'a répondu. Un refus de plus est
    /// alors celui du site, pas d'une page.
    /// </summary>
    Task<bool> IsStillRefusing(Guid sourceId, DateOnly night, CancellationToken cancellationToken);

    /// <summary>
    /// L'adresse d'une page de la liste de cette nuit déjà lue avec succès, prise au hasard ; <c>null</c> s'il n'y en a pas.
    /// </summary>
    Task<string?> KnownPage(Guid sourceId, DateOnly night, CancellationToken cancellationToken);

    /// <summary>UC-120 R14 : les appels à l'IA déjà faits pour cette nuit, ratés compris.</summary>
    Task<NightAiCalls> AiCalls(DateOnly night, DateTimeOffset from, DateTimeOffset until, CancellationToken cancellationToken);

    Task<IReadOnlyList<OpenReading>> OpenReadings(DateOnly night, CancellationToken cancellationToken);

    /// <summary>Les annonces ajoutées depuis <paramref name="since"/> sans métier, par identifiant après <paramref name="after"/>.</summary>
    Task<IReadOnlyList<UntradedPosting>> UntradedPostings(
        DateOnly since, Guid after, int take, CancellationToken cancellationToken);

    Task<IReadOnlyList<Trade>> Trades(CancellationToken cancellationToken);

    /// <summary>
    /// UC-120 R11 : les pages à ouvrir cette nuit, la première nuit d'absence puis une fois toutes les sept lectures de la liste.
    /// Aucune si le site a refusé une page cette nuit. Par identifiant après <paramref name="after"/>.
    /// </summary>
    Task<IReadOnlyList<MissingPage>> MissingPages(
        Guid sourceId, DateOnly night, Guid after, int take, CancellationToken cancellationToken);

    /// <summary>
    /// Les groupes d'annonces du même employeur, de la même ville et du même jour, en deux langues, dont une est arrivée depuis
    /// <paramref name="since"/> : la plus ancienne d'abord, 20 par langue au plus.
    /// </summary>
    Task<IReadOnlyList<IReadOnlyList<LikePosting>>> Translations(DateOnly since, CancellationToken cancellationToken);

    /// <summary>Les sources actives à <paramref name="nights"/> nuits en échec ou plus.</summary>
    Task<IReadOnlyList<FailingSource>> FailingSources(int nights, DateOnly today, CancellationToken cancellationToken);

    Task<IReadOnlyList<string>> PreparedCountries(CancellationToken cancellationToken);
}