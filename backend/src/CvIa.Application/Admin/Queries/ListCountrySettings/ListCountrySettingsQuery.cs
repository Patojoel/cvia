using CvIa.Application.Shared;

namespace CvIa.Application.Admin.Queries.ListCountrySettings;

/// <summary>UC-081 : les réglages de tous les pays.</summary>
public sealed record ListCountrySettingsQuery : IQuery<CountrySettingsReadModel>;