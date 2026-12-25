using CvIa.Domain.JobAlerts;
using CvIa.Domain.JobSearches;

namespace CvIa.Application.JobAlerts.Ports;

/// <summary>UC-103 R3 : une recherche faite pour les alertes, partagée entre les comptes. Des annonces publiques, rien d'un candidat.</summary>
public sealed record AlertSearch(string QueryHash, IReadOnlyList<JobPosting> Postings, DateTimeOffset SearchedAt);

public interface IAlertSearches
{
    /// <summary>R3 : les recherches permises par jour chez le fournisseur, tous comptes réunis.</summary>
    int SearchesPerDay { get; }

    Task<AlertSearch?> Find(string queryHash, CancellationToken cancellationToken);

    Task<int> CountSince(DateTimeOffset since, CancellationToken cancellationToken);

    Task Put(AlertSearch search, CancellationToken cancellationToken);
}

/// <summary>R3 (R12 du PRD) : les annonces déjà lues par lien, sur un site d'emploi public, encore ouvertes, les plus récentes d'abord.</summary>
public interface IReadOffersReader
{
    Task<IReadOnlyList<AlertPosting>> Latest(DateOnly today, CancellationToken cancellationToken);
}