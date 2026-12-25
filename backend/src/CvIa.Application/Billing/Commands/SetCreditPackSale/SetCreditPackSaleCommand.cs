using CvIa.Application.Shared;

namespace CvIa.Application.Billing.Commands.SetCreditPackSale;

/// <summary>UC-079 : retirer un pack de la vente, ou l'y remettre.</summary>
public sealed record SetCreditPackSaleCommand(Guid AdminId, string CountryCode, Guid PackId, bool OnSale, bool ConfirmCloseTopUp, int Version) : ICommand<SetCreditPackSaleResponse>;