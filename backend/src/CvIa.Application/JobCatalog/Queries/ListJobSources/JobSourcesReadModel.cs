using CvIa.Application.JobCatalog.Queries.GetJobCatalogOverview;

namespace CvIa.Application.JobCatalog.Queries.ListJobSources;

/// <summary>Une source d'un pays.</summary>
/// <param name="Id">Identifiant de la source.</param>
/// <param name="Name">Nom du site, tel qu'importé : à afficher comme du texte.</param>
/// <param name="Category">Catégorie écrite dans la liste, éventuellement vide.</param>
/// <param name="SiteUrl">Adresse du site, en http ou https.</param>
/// <param name="ListUrl">Adresse de la liste d'offres, si elle est connue.</param>
/// <param name="Mode">Mode de lecture : html, api, sitemap, rss, browser ou manual ; vide s'il n'est pas connu.</param>
/// <param name="Step">Étape : to_check, active, stopped, broken ou discarded.</param>
/// <param name="StepSince">Date de l'étape.</param>
/// <param name="Reason">Raison de l'étape, s'il y en a une.</param>
/// <param name="OpenPostings">Annonces ouvertes que la source porte.</param>
/// <param name="LastReadOn">Dernière lecture réussie, vide si jamais.</param>
/// <param name="FailedNights">Nuits de suite en échec.</param>
/// <param name="FailureReason">La raison du dernier échec, un code.</param>
public sealed record JobSourceReadModel(
    Guid Id,
    string Name,
    string Category,
    string SiteUrl,
    string? ListUrl,
    string? Mode,
    string Step,
    DateTimeOffset StepSince,
    string? Reason,
    int OpenPostings,
    DateOnly? LastReadOn,
    int FailedNights,
    string? FailureReason);

/// <summary>Une page de sources.</summary>
/// <param name="Sources">Les sources de la page.</param>
/// <param name="Counts">Le nombre de sources du pays par étape, quel que soit le filtre.</param>
/// <param name="Page">La page lue : la dernière si celle demandée n'existe pas.</param>
/// <param name="Total">Le nombre de sources de l'étape demandée.</param>
public sealed record JobSourcesReadModel(
    IReadOnlyList<JobSourceReadModel> Sources, JobSourceStepCountsReadModel Counts, int Page, int Total);