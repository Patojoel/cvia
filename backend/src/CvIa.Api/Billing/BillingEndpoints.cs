using System.ComponentModel.DataAnnotations;

using CvIa.Api.Billing.Mappers;
using CvIa.Api.Billing.Requests;
using CvIa.Api.Shared.RateLimiting;
using CvIa.Application.Billing.Commands.StartPayment;
using CvIa.Application.Billing.Ports;
using CvIa.Application.Billing.Queries.GetMyCreditPacks;
using CvIa.Application.Billing.Queries.GetMyCredits;
using CvIa.Application.Billing.Queries.GetMyPayment;
using CvIa.Application.Billing.Queries.GetMyPaymentMethods;
using CvIa.Application.Billing.Queries.ListMyCreditEntries;
using CvIa.Application.Shared;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CvIa.Api.Billing;

public static class BillingEndpoints
{
    public static IEndpointRouteBuilder MapBilling(this IEndpointRouteBuilder api)
    {
        // UC-021 : le compte est celui du jeton (R8) ; un compte sans mouvement lit 0 et une liste vide.
        api.MapGet("/me/credits", (ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                queries.Send(new GetMyCreditsQuery(user.UserId), ct))
            .RequireAuthorization()
            .WithTags("Credits")
            .WithName("GetMyCredits")
            .WithSummary("Lire le solde et les derniers mouvements de crédits de l'utilisateur connecté")
            .Produces<MyCreditsReadModel>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        api.MapGet("/me/credits/entries", async Task<Ok<MyCreditEntriesReadModel>> (
                [Range(1, int.MaxValue)] int? page,
                [Range(1, PageRequest.MaxSize)] int? size,
                ICurrentUser user,
                IQueryDispatcher queries,
                CancellationToken ct) =>
                    TypedResults.Ok(await queries.Send(new ListMyCreditEntriesQuery(user.UserId, PageRequest.Of(page, size)), ct)))
            .RequireAuthorization()
            .RequireRateLimiting(RateLimitPolicies.MyHistoriesPerUser)
            .WithTags("Credits")
            .WithName("ListMyCreditEntries")
            .WithSummary("Lire l'historique des crédits de l'utilisateur connecté, page par page")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        // UC-022 : les packs du pays du compte (R1), jamais d'un pays passé par le client ; un pays sans pack lit une liste vide (R6).
        api.MapGet("/me/credit-packs", (ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                queries.Send(new GetMyCreditPacksQuery(user.UserId), ct))
            .RequireAuthorization()
            .WithTags("Credits")
            .WithName("GetMyCreditPacks")
            .WithSummary("Lire les packs de crédits du pays de l'utilisateur connecté, avec leur prix en devise locale")
            .Produces<CreditPacksReadModel>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        MapPayments(api);
        return api;
    }

    private static void MapPayments(IEndpointRouteBuilder api)
    {
        // UC-023 R4 : les moyens de paiement du pays du compte, dans l'ordre d'affichage.
        api.MapGet("/me/payment-methods", (ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                queries.Send(new GetMyPaymentMethodsQuery(user.UserId), ct))
            .RequireAuthorization()
            .WithTags("Payments")
            .WithName("GetMyPaymentMethods")
            .WithSummary("Lire les moyens de paiement ouverts dans le pays de l'utilisateur connecté")
            .Produces<PaymentMethodsReadModel>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        // UC-023 : lance l'encaissement ; les crédits arrivent à la confirmation du fournisseur. Un rejeu de la clé rend le même paiement (R7).
        api.MapPost("/me/payments", async Task<Results<Created<StartPaymentResponse>, ProblemHttpResult>> (
                [FromHeader(Name = IdempotencyKeys.HeaderName)] string? idempotencyKey,
                StartPaymentRequest body,
                ICurrentUser user,
                ICommandDispatcher commands,
                CancellationToken ct) =>
                {
                    if (!IdempotencyKeys.IsValid(idempotencyKey))
                    {
                        return IdempotencyKeys.Missing();
                    }

                    var response = await commands.Send(StartPaymentMapper.ToCommand(idempotencyKey!, body, user), ct);
                    return TypedResults.Created($"/api/v1/me/payments/{response.PaymentId}", response);
                })
            .RequireAuthorization()
            .RequireRateLimiting(RateLimitPolicies.PaymentsPerUser)
            .WithTags("Payments")
            .WithName("StartPayment")
            .WithSummary("Payer un pack de crédits par Mobile Money (en-tête Idempotency-Key obligatoire)")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        // UC-023 R8, R11 : le statut déduit ; un paiement absent ou d'un autre compte répond 404.
        api.MapGet("/me/payments/{paymentId:guid}", (Guid paymentId, ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                queries.Send(new GetMyPaymentQuery(user.UserId, paymentId), ct))
            .RequireAuthorization()
            .WithTags("Payments")
            .WithName("GetMyPayment")
            .WithSummary("Lire un paiement de l'utilisateur connecté et son statut (pending, expired, confirmed, failed)")
            .Produces<PaymentReadModel>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        // UC-023 R8 : la réponse du fournisseur. Anonyme (le fournisseur n'a pas de compte) : seule la signature fait foi. Pas d'en-tête CSRF.
        api.MapPost("/webhooks/payments/{provider}", async (
                string provider, HttpRequest request, IPaymentProviders providers, ICommandDispatcher commands, IPaymentAlerts alerts,
                CancellationToken ct) =>
                {
                    await PaymentWebhooks.Receive(provider, request, providers, commands, alerts, ct);
                    return TypedResults.Ok();
                })
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitPolicies.WebhooksPerIp)
            .ExcludeFromDescription()
            .WithName("ReceivePaymentWebhook");
    }
}