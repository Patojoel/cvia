using CvIa.Application.Shared;

namespace CvIa.Application.Admin.Queries.GetCountryCreditPacks;

/// <summary>UC-077 à UC-079 : tous les packs d'un pays, en vente ou non, vus par l'admin.</summary>
public sealed record GetCountryCreditPacksQuery(string CountryCode) : IQuery<CountryCreditPacksReadModel>;