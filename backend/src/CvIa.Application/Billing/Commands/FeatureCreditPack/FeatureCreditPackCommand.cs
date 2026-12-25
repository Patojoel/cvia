using CvIa.Application.Shared;

namespace CvIa.Application.Billing.Commands.FeatureCreditPack;

/// <summary>UC-078 R3 : mettre un pack en avant, ou aucun.</summary>
public sealed record FeatureCreditPackCommand(Guid AdminId, string CountryCode, Guid? PackId, int Version) : ICommand<FeatureCreditPackResponse>;