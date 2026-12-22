using CvIa.Application.Shared;

namespace CvIa.Application.Billing.Commands.RecordPaymentLaunch;

/// <summary>Dernière étape de <c>StartPayment</c> : la référence rendue par le fournisseur (UC-023 I1).</summary>
public sealed record RecordPaymentLaunchCommand(Guid PaymentId, string ProviderRef) : ICommand<RecordPaymentLaunchResponse>;