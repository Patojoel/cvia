using CvIa.Application.Shared;
using CvIa.Domain.Billing.Payments;

namespace CvIa.Application.Billing.Commands.SavePaymentMethodOpen;

/// <summary>UC-080 : enregistrer l'ouverture ou la fermeture, une fois l'opérateur vérifié (<c>SetPaymentMethodOpen</c>).</summary>
public sealed record SavePaymentMethodOpenCommand(Guid AdminId, string CountryCode, PaymentMethod Method, bool IsOpen, bool ConfirmCloseTopUp, int Version)
    : ICommand<SavePaymentMethodOpenResponse>;