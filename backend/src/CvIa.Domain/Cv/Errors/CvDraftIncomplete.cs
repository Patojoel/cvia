using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Cv.Errors;

/// <summary>UC-031 : le parcours ne peut pas se terminer sans le nom du candidat.</summary>
public sealed class CvDraftIncomplete() : BusinessRuleViolation("CV_DRAFT_INCOMPLETE", "Indiquez au moins votre nom avant de créer votre CV.");