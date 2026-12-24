using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Cv.Errors;

/// <summary>UC-069 R8 : le CV adapté ressemble trop au CV global : nouvelle tentative, puis échec et crédits rendus.</summary>
public sealed class TailoringUnchanged()
    : ServiceUnavailableError("TAILORING_UNCHANGED", "Votre CV a trop peu changé pour cette offre. Vos crédits vous sont rendus.");