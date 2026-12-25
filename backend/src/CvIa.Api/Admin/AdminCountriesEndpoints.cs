using CvIa.Api.Admin.Mappers;
using CvIa.Api.Admin.Requests;
using CvIa.Application.Admin.Queries.GetCountryCreditPacks;
using CvIa.Application.Admin.Queries.GetCountryPaymentMethods;
using CvIa.Application.Admin.Queries.ListCountrySettings;
using CvIa.Application.Billing.Commands.AddCreditPack;
using CvIa.Application.Shared;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CvIa.Api.Admin;

/// <summary>UC-077 à UC-081 : les réglages d'un pays et de sa devise.</summary>
internal static class AdminCountriesEndpoints
{
    private const string Country = "/countries/{countryCode:length(2)}";

    public static void MapAdminCountries(this RouteGroupBuilder admin)
    {
        var country = admin.MapGroup(Country)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
        MapCreditPacks(country);
        MapCountrySettings(country);
        MapAllCountries(admin);
    }

    private static void MapCountrySettings(RouteGroupBuilder country)
    {
        country.MapGet("/payment-methods", async Task<Ok<CountryPaymentMethodsReadModel>> (
                string countryCode, IQueryDispatcher queries, CancellationToken ct) =>
                    TypedResults.Ok(await queries.Send(new GetCountryPaymentMethodsQuery(countryCode), ct)))
            .WithName("GetCountryPaymentMethods")
            .WithSummary("Les moyens de paiement d'un pays, ouverts ou fermés");

        country.MapPut("/payment-methods/{method}", async Task<NoContent> (
                string countryCode, string method, SetPaymentMethodRequest body, ICurrentUser user, ICommandDispatcher commands,
                CancellationToken ct) =>
            {
                await commands.Send(CountrySettingsMapper.ToCommand(countryCode, method, body, user), ct);
                return TypedResults.NoContent();
            })
            .WithName("SetPaymentMethodOpen")
            .WithSummary("Ouvrir ou fermer un moyen de paiement")
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        country.MapPut("/welcome-bonus", async Task<NoContent> (
                string countryCode, SetWelcomeBonusRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
            {
                await commands.Send(CountrySettingsMapper.ToCommand(countryCode, body, user), ct);
                return TypedResults.NoContent();
            })
            .WithName("SetWelcomeBonus")
            .WithSummary("Régler les crédits de bienvenue d'un pays")
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        country.MapPut("/default-language", async Task<NoContent> (
                string countryCode, SetDefaultLanguageRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
            {
                await commands.Send(CountrySettingsMapper.ToCommand(countryCode, body, user), ct);
                return TypedResults.NoContent();
            })
            .WithName("SetCountryDefaultLanguage")
            .WithSummary("Régler la langue par défaut d'un pays")
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static void MapAllCountries(RouteGroupBuilder admin)
    {
        admin.MapGet("/countries", async Task<Ok<CountrySettingsReadModel>> (IQueryDispatcher queries, CancellationToken ct) =>
                TypedResults.Ok(await queries.Send(new ListCountrySettingsQuery(), ct)))
            .WithName("ListCountrySettings")
            .WithSummary("Les réglages de tous les pays")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        admin.MapPut("/currencies/{currency:length(3)}/usd-rate", async Task<NoContent> (
                string currency, SetUsdRateRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
            {
                await commands.Send(CountrySettingsMapper.ToCommand(currency, body, user), ct);
                return TypedResults.NoContent();
            })
            .WithName("SetUsdExchangeRate")
            .WithSummary("Régler le taux de change d'une devise")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
    }

    private static void MapCreditPacks(RouteGroupBuilder country)
    {
        country.MapGet("/credit-packs", async Task<Ok<CountryCreditPacksReadModel>> (
                string countryCode, IQueryDispatcher queries, CancellationToken ct) =>
                    TypedResults.Ok(await queries.Send(new GetCountryCreditPacksQuery(countryCode), ct)))
            .WithName("GetCountryCreditPacks")
            .WithSummary("Les packs d'un pays, en vente ou non");

        country.MapPost("/credit-packs", async Task<Created<AddCreditPackResponse>> (
                string countryCode, AddCreditPackRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                    TypedResults.Created(
                        $"/api/v1/admin/countries/{countryCode}/credit-packs",
                        await commands.Send(CreditPackSettingsMapper.ToCommand(countryCode, body, user), ct)))
            .WithName("AddCreditPack")
            .WithSummary("Créer un pack, hors vente")
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        country.MapPut("/credit-packs/{packId:guid}", async Task<NoContent> (
                string countryCode, Guid packId, ReviseCreditPackRequest body, ICurrentUser user, ICommandDispatcher commands,
                CancellationToken ct) =>
            {
                await commands.Send(CreditPackSettingsMapper.ToCommand(countryCode, packId, body, user), ct);
                return TypedResults.NoContent();
            })
            .WithName("ReviseCreditPack")
            .WithSummary("Modifier les noms, les crédits, le prix ou la position d'un pack")
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        country.MapPut("/featured-pack", async Task<NoContent> (
                string countryCode, FeatureCreditPackRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
            {
                await commands.Send(CreditPackSettingsMapper.ToCommand(countryCode, body, user), ct);
                return TypedResults.NoContent();
            })
            .WithName("FeatureCreditPack")
            .WithSummary("Mettre un pack en avant, ou aucun")
            .ProducesProblem(StatusCodes.Status409Conflict);

        country.MapPut("/credit-packs/{packId:guid}/sale", async Task<NoContent> (
                string countryCode, Guid packId, SetCreditPackSaleRequest body, ICurrentUser user, ICommandDispatcher commands,
                CancellationToken ct) =>
            {
                await commands.Send(CreditPackSettingsMapper.ToCommand(countryCode, packId, body, user), ct);
                return TypedResults.NoContent();
            })
            .WithName("SetCreditPackSale")
            .WithSummary("Retirer un pack de la vente, ou l'y remettre")
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
    }
}