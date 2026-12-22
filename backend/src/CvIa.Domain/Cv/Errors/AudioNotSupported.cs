using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Cv.Errors;

/// <summary>UC-033 : enregistrement vide, trop long ou dans un format non lu.</summary>
public sealed class AudioNotSupported() : BusinessRuleViolation("AUDIO_NOT_SUPPORTED", "Cet enregistrement n'a pas pu être lu. Réessayez, 2 minutes au plus, ou écrivez votre réponse.");