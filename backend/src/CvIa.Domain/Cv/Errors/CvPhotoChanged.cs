using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Cv.Errors;

/// <summary>UC-046 R8 : la photo a été remplacée pendant sa retouche ; la retouche échoue et les crédits reviennent.</summary>
public sealed class CvPhotoChanged() : ConflictError("PHOTO_CHANGED", "Votre photo a changé pendant la retouche. Vos crédits vous sont rendus.");