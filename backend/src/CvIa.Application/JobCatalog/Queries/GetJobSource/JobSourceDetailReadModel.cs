using CvIa.Domain.JobCatalog;

namespace CvIa.Application.JobCatalog.Queries.GetJobSource;

/// <summary>Le dernier essai d'une source. Ses textes viennent d'un site inconnu : à afficher comme du texte.</summary>
/// <param name="JobId">La tâche de l'essai.</param>
/// <param name="Revision">La révision de l'accès essayée.</param>
/// <param name="RequestedAt">Date de la demande.</param>
/// <param name="State">running, done ou failed.</param>
/// <param name="ErrorCode">Pourquoi la tâche a échoué.</param>
/// <param name="ReadCount">Annonces lues avec leur poste : l'essai est réussi à partir d'une.</param>
/// <param name="CostUsdMicros">Coût d'IA en micro-dollars ; vide s'il est inconnu.</param>
/// <param name="LinksFound">Liens d'annonces trouvés dans la liste.</param>
/// <param name="Failure">Pourquoi la liste n'a pas été lue.</param>
/// <param name="SuggestedLinkFilter">Filtre de liens proposé quand la source n'en a pas.</param>
/// <param name="Postings">Les annonces lues, champs vides compris, jamais le contact.</param>
/// <param name="Refused">Les pages écartées et pourquoi.</param>
public sealed record JobSourceTrialReadModel(
    Guid JobId,
    int Revision,
    DateTimeOffset RequestedAt,
    string State,
    string? ErrorCode,
    int? ReadCount,
    long? CostUsdMicros,
    int LinksFound,
    string? Failure,
    string? SuggestedLinkFilter,
    IReadOnlyList<CatalogReading> Postings,
    IReadOnlyList<RefusedPage> Refused);

/// <summary>La réponse de robots.txt pour l'adresse de la liste.</summary>
/// <param name="Verdict">allowed, forbidden ou unreachable.</param>
/// <param name="DelaySeconds">Délai demandé entre deux pages, s'il y en a un.</param>
/// <param name="CheckedAt">Date de la lecture.</param>
public sealed record JobSourceRobotsReadModel(string Verdict, int? DelaySeconds, DateTimeOffset CheckedAt);

/// <summary>Les conditions d'utilisation, lues par une personne.</summary>
/// <param name="Verdict">silent, allowed, forbidden ou link_required.</param>
/// <param name="Note">Ce qui a été noté, éventuellement vide : à afficher comme du texte.</param>
/// <param name="ReviewerName">Qui les a lues.</param>
/// <param name="ReviewedOn">Quand.</param>
public sealed record JobSourceTermsReadModel(string Verdict, string Note, string ReviewerName, DateOnly ReviewedOn);

/// <summary>Une source et son contrôle.</summary>
/// <param name="Id">Identifiant de la source.</param>
/// <param name="Version">À renvoyer avec le changement de l'accès ou des conditions.</param>
/// <param name="CountryCode">Pays de la source.</param>
/// <param name="Name">Nom du site : à afficher comme du texte.</param>
/// <param name="Category">Catégorie, éventuellement vide.</param>
/// <param name="SiteUrl">Adresse du site.</param>
/// <param name="ListUrl">Adresse de la liste d'offres.</param>
/// <param name="Mode">html, api, sitemap, rss, browser ou manual.</param>
/// <param name="Platform">Logiciel de recrutement.</param>
/// <param name="LinkFilter">Ce qu'un lien d'offre contient.</param>
/// <param name="RequestBody">Corps envoyé à une API.</param>
/// <param name="Revision">Augmente quand l'adresse ou le mode change.</param>
/// <param name="Step">to_check, active, stopped, broken ou discarded.</param>
/// <param name="StepSince">Date de l'étape.</param>
/// <param name="Reason">Raison écrite de l'étape : mise à l'écart ou accord du site.</param>
/// <param name="Robots">Vide tant que robots.txt n'a pas été lu pour cette adresse.</param>
/// <param name="Terms">Vide tant que personne n'a noté les conditions.</param>
/// <param name="Missing">Ce qui manque pour activer : listUrl, mode, robots, terms, trial.</param>
/// <param name="Refusals">Ce qui refuse la lecture : robots_forbidden, terms_forbidden, terms_link_required, site_blocked (un nouvel essai sans refus le lève). La source s'écarte.</param>
/// <param name="LastTrial">Le dernier essai, vide avant le premier.</param>
/// <param name="OpenPostings">Annonces ouvertes que la source porte.</param>
/// <param name="LastReadOn">Dernière lecture réussie, vide si jamais.</param>
/// <param name="FailedNights">Nuits de suite en échec.</param>
/// <param name="FailureReason">La raison du dernier échec, un code.</param>
public sealed record JobSourceDetailReadModel(
    Guid Id,
    int Version,
    string CountryCode,
    string Name,
    string Category,
    string SiteUrl,
    string? ListUrl,
    string? Mode,
    string? Platform,
    string? LinkFilter,
    string? RequestBody,
    int Revision,
    string Step,
    DateTimeOffset StepSince,
    string? Reason,
    JobSourceRobotsReadModel? Robots,
    JobSourceTermsReadModel? Terms,
    IReadOnlyList<string> Missing,
    IReadOnlyList<string> Refusals,
    JobSourceTrialReadModel? LastTrial = null,
    int OpenPostings = 0,
    DateOnly? LastReadOn = null,
    int FailedNights = 0,
    string? FailureReason = null);