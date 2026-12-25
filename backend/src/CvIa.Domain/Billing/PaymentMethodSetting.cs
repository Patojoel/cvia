using CvIa.Domain.Billing.Payments;

namespace CvIa.Domain.Billing;

/// <summary>Un moyen de paiement connu d'un pays (UC-080 R1), ouvert ou fermé.</summary>
public sealed record PaymentMethodSetting(PaymentMethod Method, string Provider, short Position, bool IsOpen);