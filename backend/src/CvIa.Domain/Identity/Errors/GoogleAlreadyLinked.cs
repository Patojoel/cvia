using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Identity.Errors;

/// <summary>UC-013 R2 : un compte n'a qu'un compte Google.</summary>
public sealed class GoogleAlreadyLinked() : ConflictError("GOOGLE_ALREADY_LINKED", "Un compte Google est déjà lié à votre compte.");