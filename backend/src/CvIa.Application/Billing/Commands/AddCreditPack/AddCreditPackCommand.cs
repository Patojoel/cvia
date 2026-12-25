using CvIa.Application.Shared;

namespace CvIa.Application.Billing.Commands.AddCreditPack;

/// <summary>UC-077 : créer un pack pour un pays.</summary>
public sealed record AddCreditPackCommand(Guid AdminId, string CountryCode, Guid PackId, string NameFr, string NameEn, int Credits, long PriceMinor, int Version) : ICommand<AddCreditPackResponse>;