using CvIa.Application.Shared;

namespace CvIa.Application.JobCatalog.Queries.SearchCatalogPostings;

/// <summary>UC-119 R14 : retrouver l'annonce signalée, par son titre ou son adresse.</summary>
public sealed record SearchCatalogPostingsQuery(string CountryCode, string Text) : IQuery<CatalogPostingsReadModel>;