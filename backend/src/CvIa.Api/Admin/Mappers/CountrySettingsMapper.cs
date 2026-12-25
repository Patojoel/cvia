using CvIa.Api.Admin.Requests;
using CvIa.Application.Billing.Commands.SetPaymentMethodOpen;
using CvIa.Application.Billing.Commands.SetUsdExchangeRate;
using CvIa.Application.Billing.Commands.SetWelcomeBonus;
using CvIa.Application.Identity.Commands.ChangeCountryDefaultLanguage;
using CvIa.Application.Shared;
using CvIa.Domain.Billing.Errors;
using CvIa.Domain.Billing.Payments;
using CvIa.Domain.Identity;

namespace CvIa.Api.Admin.Mappers;

internal static class CountrySettingsMapper
{
    public static SetPaymentMethodOpenCommand ToCommand(
        string countryCode, string method, SetPaymentMethodRequest body, ICurrentUser admin) =>
        new(
            admin.UserId,
            countryCode,
            PaymentMethodCodes.TryParse(method, out var parsed) ? parsed : throw new PaymentMethodNotFound(),
            body.IsOpen,
            body.ConfirmCloseTopUp,
            body.Version);

    public static SetWelcomeBonusCommand ToCommand(string countryCode, SetWelcomeBonusRequest body, ICurrentUser admin) =>
        new(admin.UserId, countryCode, body.Credits, body.Version);

    public static ChangeCountryDefaultLanguageCommand ToCommand(string countryCode, SetDefaultLanguageRequest body, ICurrentUser admin) =>
        new(admin.UserId, countryCode, IdentityCodes.ParseLanguage(body.Language), body.Version);

    public static SetUsdExchangeRateCommand ToCommand(string currency, SetUsdRateRequest body, ICurrentUser admin) =>
        new(admin.UserId, currency, body.MinorPerUsd, body.Version);
}