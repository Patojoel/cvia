using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Identity.Errors;

/// <summary>UC-081 : réglages d'un pays inconnu.</summary>
public sealed class CountryNotFound() : NotFoundError("COUNTRY_NOT_FOUND", "Ce pays n'existe pas.");