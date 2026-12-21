using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Identity.Errors;

/// <summary>Le compte du jeton n'existe plus.</summary>
public sealed class UserNotFound() : NotFoundError("USER_NOT_FOUND", "Ce compte n'existe pas.");