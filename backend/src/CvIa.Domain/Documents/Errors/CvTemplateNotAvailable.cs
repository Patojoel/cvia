using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Documents.Errors;

/// <summary>UC-041 R3 : un modèle inconnu, ou qui n'est pas proposé dans le pays du compte.</summary>
public sealed class CvTemplateNotAvailable() : BusinessRuleViolation("CV_TEMPLATE_NOT_AVAILABLE", "Ce modèle n'est pas disponible.");