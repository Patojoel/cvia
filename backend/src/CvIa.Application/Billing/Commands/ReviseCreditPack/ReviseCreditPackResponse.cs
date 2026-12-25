namespace CvIa.Application.Billing.Commands.ReviseCreditPack;

public sealed record ReviseCreditPackResponse(Guid PackId, bool IsRevised);