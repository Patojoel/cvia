using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Documents.Errors;

/// <summary>Le pays du compte n'a pas de réglages de mise en page en base (R3) : une donnée de référence manque.</summary>
public sealed class DocumentCountryNotConfigured() : NotFoundError("DOCUMENT_COUNTRY_NOT_CONFIGURED", "La mise en page n'est pas encore disponible dans votre pays.");