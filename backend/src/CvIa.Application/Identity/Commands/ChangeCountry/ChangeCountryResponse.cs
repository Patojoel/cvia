namespace CvIa.Application.Identity.Commands.ChangeCountry;

/// <summary><paramref name="IsChanged"/> est faux si le compte était déjà de ce pays.</summary>
public sealed record ChangeCountryResponse(Guid UserId, string CountryCode, bool IsChanged);