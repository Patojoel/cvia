using CvIa.Application.Shared;

namespace CvIa.Application.Billing.Commands.ReviseCreditPack;

/// <summary>UC-078 : modifier un pack.</summary>
public sealed record ReviseCreditPackCommand(
    Guid AdminId, string CountryCode, Guid PackId, string NameFr, string NameEn, int Credits, long PriceMinor, int Position, int Version) : ICommand<ReviseCreditPackResponse>;