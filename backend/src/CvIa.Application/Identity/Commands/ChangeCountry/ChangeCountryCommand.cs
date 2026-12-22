using CvIa.Application.Shared;

namespace CvIa.Application.Identity.Commands.ChangeCountry;

/// <summary>UC-007b : le compte connecté change de pays.</summary>
public sealed record ChangeCountryCommand(Guid UserId, string CountryCode) : ICommand<ChangeCountryResponse>;