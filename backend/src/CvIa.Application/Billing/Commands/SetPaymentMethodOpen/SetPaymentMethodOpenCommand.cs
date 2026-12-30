using CvIa.Application.Shared;
using CvIa.Domain.Billing.Payments;

namespace CvIa.Application.Billing.Commands.SetPaymentMethodOpen;

/// <summary>UC-080 : ouvrir ou fermer un moyen de paiement.</summary>
public sealed record SetPaymentMethodOpenCommand(Guid AdminId, string CountryCode, PaymentMethod Method, bool IsOpen, bool ConfirmCloseTopUp, int Version)
    : ICommand<SetPaymentMethodOpenResponse>, ICommandInSteps;