using CvIa.Api.Admin.Requests;
using CvIa.Application.Billing.Commands.AddCreditPack;
using CvIa.Application.Billing.Commands.FeatureCreditPack;
using CvIa.Application.Billing.Commands.ReviseCreditPack;
using CvIa.Application.Billing.Commands.SetCreditPackSale;
using CvIa.Application.Shared;

namespace CvIa.Api.Admin.Mappers;

internal static class CreditPackSettingsMapper
{
    public static AddCreditPackCommand ToCommand(string countryCode, AddCreditPackRequest body, ICurrentUser admin) =>
        new(admin.UserId, countryCode, body.Id, body.NameFr, body.NameEn, body.Credits, body.PriceMinor, body.Version);

    public static ReviseCreditPackCommand ToCommand(string countryCode, Guid packId, ReviseCreditPackRequest body, ICurrentUser admin) =>
        new(admin.UserId, countryCode, packId, body.NameFr, body.NameEn, body.Credits, body.PriceMinor, body.Position, body.Version);

    public static FeatureCreditPackCommand ToCommand(string countryCode, FeatureCreditPackRequest body, ICurrentUser admin) =>
        new(admin.UserId, countryCode, body.PackId, body.Version);

    public static SetCreditPackSaleCommand ToCommand(string countryCode, Guid packId, SetCreditPackSaleRequest body, ICurrentUser admin) =>
        new(admin.UserId, countryCode, packId, body.OnSale, body.ConfirmCloseTopUp, body.Version);
}