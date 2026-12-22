using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Identity.Errors;

/// <summary>UC-013 R3 : ce compte Google est déjà celui d'un autre compte (sans fusion).</summary>
public sealed class GoogleAccountTaken() : ConflictError("GOOGLE_ACCOUNT_TAKEN", "Ce compte Google est déjà utilisé par un autre compte.");