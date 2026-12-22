namespace CvIa.Domain.Identity;

/// <summary>
/// UC-010 : la demande de suppression du compte, confirmée par un code (<c>sms</c>) ou par Google (<c>google</c>). Sans retour (décision du
/// user 2026-12-21) : le compte ne se connecte plus, et il est effacé <see cref="User.DeletionGracePeriod"/> plus tard (UC-011).
/// </summary>
public sealed record UserDeletion(DateTimeOffset RequestedAt, string ConfirmedBy);

/// <summary>UC-007b : un changement de pays, gardé pour la limite d'un changement tous les 30 jours.</summary>
public sealed record CountryChange(Guid Id, string FromCountry, string ToCountry, DateTimeOffset ChangedAt);