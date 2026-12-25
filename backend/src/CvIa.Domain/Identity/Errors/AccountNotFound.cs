using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Identity.Errors;

/// <summary>UC-074 à UC-076 : le compte visé par un admin n'existe pas (ou plus).</summary>
public sealed class AccountNotFound() : NotFoundError("ACCOUNT_NOT_FOUND", "Ce compte n'existe pas.");