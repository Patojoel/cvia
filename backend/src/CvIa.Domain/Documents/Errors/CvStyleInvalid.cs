using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Documents.Errors;

/// <summary>UC-048 : une police, une taille, un espacement, une forme ou un code couleur inconnus.</summary>
public sealed class CvStyleInvalid() : BusinessRuleViolation("CV_STYLE_INVALID", "Ce réglage d'apparence n'existe pas.");