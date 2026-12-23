using CvIa.Api.Cv;
using CvIa.Api.Shared.RateLimiting;
using CvIa.Application.JobOffers.Commands.CorrectJobOfferSheet;
using CvIa.Application.JobOffers.Commands.SubmitJobOffer;
using CvIa.Application.JobOffers.Commands.SubmitJobOfferLink;
using CvIa.Application.JobOffers.Queries.GetMyJobOffer;
using CvIa.Application.JobOffers.Queries.GetMyJobOfferMatch;
using CvIa.Application.Shared;
using CvIa.Domain.JobOffers;
using CvIa.Domain.JobOffers.Errors;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CvIa.Api.JobOffers;

public static class JobOffersEndpoints
{
    public static IEndpointRouteBuilder MapJobOffers(this IEndpointRouteBuilder api)
    {
        var offers = api.MapGroup("/me/job-offers").WithTags("JobOffers").RequireAuthorization();

        // UC-050 : gratuit, lu en tâche de fond ; 20 offres sur 24 h (R6). Le même id renvoyé rend la même offre.
        offers.MapPost("", async Task<Accepted<SubmitJobOfferResponse>> (
                SubmitJobOfferTextRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                {
                    var response = await commands.Send(JobOfferMappers.ToCommand(body, user), ct);
                    return TypedResults.Accepted($"/api/v1/me/job-offers/{response.OfferId}", response);
                })
            .RequireRateLimiting(RateLimitPolicies.JobOffersPerUser)
            .WithName("SubmitJobOfferText")
            .WithSummary("Donner une offre par son texte, lue gratuitement en tâche de fond")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        // UC-051 : multipart, champ « image » (JPG, PNG ou WEBP, 10 Mo), champ « id » (UUID du front) ; type lu sur le contenu.
        offers.MapPost("/images", async Task<Accepted<SubmitJobOfferResponse>> (
                HttpRequest request, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                {
                    var (image, form) = await Uploads.Read(request, "image", JobOfferRules.MaxImageBytes, () => new JobOfferImageNotSupported(), ct);
                    if (!Guid.TryParse(form["id"], out var offerId) || offerId == Guid.Empty)
                    {
                        throw new JobOfferImageNotSupported();
                    }

                    var response = await commands.Send(JobOfferMappers.ToCommand(offerId, image, user), ct);
                    return TypedResults.Accepted($"/api/v1/me/job-offers/{response.OfferId}", response);
                })
            .DisableAntiforgery()
            .RequireRateLimiting(RateLimitPolicies.JobOffersPerUser)
            .WithName("SubmitJobOfferImage")
            .WithSummary("Donner une offre par sa capture ou sa photo, lue gratuitement par l'IA vision")
            .Accepts<IFormFile>("multipart/form-data")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        // UC-052 : gratuit ; un lien déjà lu depuis moins de 30 jours donne la fiche tout de suite (201, sans tâche), sinon 202.
        offers.MapPost("/links", async Task<Results<Created<SubmitJobOfferResponse>, Accepted<SubmitJobOfferResponse>>> (
                SubmitJobOfferLinkRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                {
                    var response = await commands.Send(JobOfferMappers.ToCommand(body, user), ct);
                    var location = $"/api/v1/me/job-offers/{response.OfferId}";
                    return response.JobId is null ? TypedResults.Created(location, response) : TypedResults.Accepted(location, response);
                })
            .RequireRateLimiting(RateLimitPolicies.JobOffersPerUser)
            .WithName("SubmitJobOfferLink")
            .WithSummary("Donner une offre par son lien, lue gratuitement (réutilisée tout de suite si déjà lue)")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        offers.MapGet("/{offerId:guid}", (Guid offerId, ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                queries.Send(new GetMyJobOfferQuery(user.UserId, offerId), ct))
            .WithName("GetMyJobOffer")
            .WithSummary("Lire une offre : en lecture, prête avec sa fiche, ou en échec avec son code")
            .Produces<JobOfferReadModel>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        // UC-054 : gratuit, recalculé à chaque lecture (fiche corrigée, CV modifié). Sans CV global : 404 GLOBAL_CV_NOT_FOUND.
        offers.MapGet("/{offerId:guid}/match", (Guid offerId, ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                queries.Send(new GetMyJobOfferMatchQuery(user.UserId, offerId), ct))
            .WithName("GetMyJobOfferMatch")
            .WithSummary("Voir son score de correspondance avec l'offre, et les compétences présentes et manquantes (gratuit)")
            .Produces<JobOfferMatchResult>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        // UC-053 : gratuit ; la correction ne vaut que pour ce candidat (R2).
        offers.MapPut("/{offerId:guid}/sheet", (
                Guid offerId, CorrectJobOfferSheetRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                commands.Send(JobOfferMappers.ToCommand(offerId, body, user), ct))
            .WithName("CorrectJobOfferSheet")
            .WithSummary("Corriger la fiche d'une offre (gratuit)")
            .Produces<CorrectJobOfferSheetResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        return api;
    }
}