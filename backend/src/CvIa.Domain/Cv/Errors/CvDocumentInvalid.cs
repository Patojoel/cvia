using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Cv.Errors;

/// <summary>Un document de CV hors bornes (texte trop long, trop d'entrées, date mal écrite), qu'il vienne du candidat ou de l'IA.</summary>
public sealed class CvDocumentInvalid() : BusinessRuleViolation("CV_DOCUMENT_INVALID", "Le contenu du CV est trop long ou mal formé. Raccourcissez-le puis réessayez.");