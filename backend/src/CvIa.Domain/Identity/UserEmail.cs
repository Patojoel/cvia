namespace CvIa.Domain.Identity;

/// <summary>L'e-mail d'un compte (en minuscules) et la date où il a été vérifié, ou <c>null</c>.</summary>
public sealed record UserEmail(string Address, DateTimeOffset? VerifiedAt);