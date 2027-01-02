using System.ComponentModel.DataAnnotations;

using CvIa.Api.Admin.Mappers;
using CvIa.Api.Admin.Requests;
using CvIa.Api.Billing;
using CvIa.Api.Cv;
using CvIa.Api.Shared.RateLimiting;
using CvIa.Application.JobCatalog.Commands.ImportJobSources;
using CvIa.Application.JobCatalog.Commands.RequestJobSourceTrial;
using CvIa.Application.JobCatalog.Commands.SaveJobSourceRobots;
using CvIa.Application.JobCatalog.Queries.GetJobCatalogOverview;
using CvIa.Application.JobCatalog.Queries.GetJobSearchMonth;
using CvIa.Application.JobCatalog.Queries.GetJobSource;
using CvIa.Application.JobCatalog.Queries.ListJobSources;
using CvIa.Application.JobCatalog.Queries.SearchCatalogPostings;
using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobCatalog.Errors;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CvIa.Api.Admin;

/// <summary>UC-119 : les sources d'offres d'un pays.</summary>
internal static class AdminJobCatalogEndpoints
{
    // Le formulaire autour du fichier : un fichier un peu trop gros doit encore être lu pour être dit trop gros.
    private const int FormMargin = 64 * 1024;

    public static void MapAdminJobCatalog(this RouteGroupBuilder admin)
    {
        var catalog = admin.MapGroup("/job-catalog")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        catalog.MapGet("/overview", async Task<Ok<JobCatalogOverviewReadModel>> (IQueryDispatcher queries, CancellationToken ct) =>
                TypedResults.Ok(await queries.Send(new GetJobCatalogOverviewQuery(), ct)))
            .WithName("GetJobCatalogOverview")
            .WithSummary("À traiter, les pays préparés, la dernière nuit et le budget de recherche");

        catalog.MapGet("/months/{month}", async Task<Ok<JobSearchMonthReadModel>> (
                [PastOrCurrentMonth] string month, IQueryDispatcher queries, CancellationToken ct) =>
                    TypedResults.Ok(await queries.Send(ReadJobSearchMonthMapper.ToQuery(month), ct)))
            .WithName("GetJobSearchMonth")
            .WithSummary("Les recherches, les coûts et la recette d'un mois")
            .ProducesProblem(StatusCodes.Status400BadRequest);

        catalog.MapGet("/countries/{countryCode:regex(^[A-Z]{{2}}$)}/sources", async Task<Ok<JobSourcesReadModel>> (
                string countryCode,
                [AllowedValues(null, SourceSteps.ToCheck, SourceSteps.Active, SourceSteps.Stopped, SourceSteps.Broken, SourceSteps.Discarded)]
                string? step,
                [Range(1, int.MaxValue)] int? page,
                [Range(1, PageRequest.MaxSize)] int? size,
                IQueryDispatcher queries,
                CancellationToken ct) =>
                    TypedResults.Ok(await queries.Send(new ListJobSourcesQuery(countryCode, step, PageRequest.Of(page, size)), ct)))
            .WithName("ListJobSources")
            .WithSummary("Les sources d'un pays, page par page")
            .ProducesProblem(StatusCodes.Status400BadRequest);

        // Multipart : champs « file » (Excel ou JSON, 5 Mo) et « isCountryConfirmed » (« true » si la liste ne dit pas son pays).
        catalog.MapPost("/countries/{countryCode:regex(^[A-Z]{{2}}$)}/imports", async Task<Ok<ImportJobSourcesResponse>> (
                string countryCode, HttpRequest request, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
            {
                if (request.ContentLength > JobSourceList.MaxFileBytes + FormMargin)
                {
                    throw new JobSourceListTooLarge();
                }

                var (content, form) = await Uploads.Read(
                    request, "file", JobSourceList.MaxFileBytes + FormMargin, () => new JobSourceListInvalid(), ct);
                return TypedResults.Ok(await commands.Send(ImportJobSourcesMapper.ToCommand(countryCode, content, form, user), ct));
            })
            .WithMetadata(new SourceImportRoute())
            .WithName("ImportJobSources")
            .WithSummary("Importer la liste des sources d'un pays (Excel ou JSON)")
            .Accepts<IFormFile>("multipart/form-data")
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        MapSource(catalog.MapGroup("/sources/{id:guid}"));
        MapPostings(catalog.MapGroup("/postings"));
    }

    private static void MapPostings(RouteGroupBuilder postings)
    {
        postings.MapGet("", async Task<Results<Ok<CatalogPostingsReadModel>, ValidationProblem>> (
                string countryCode, string text, IQueryDispatcher queries, CancellationToken ct) =>
                    CatalogPostingsMapper.ToQuery(countryCode, text) is { } query
                        ? TypedResults.Ok(await queries.Send(query, ct))
                        : CatalogPostingsMapper.Invalid())
            .WithName("SearchCatalogPostings")
            .WithSummary("Retrouver une annonce par son titre ou son adresse, 20 au plus, sans son contact");

        postings.MapPost("/{id:guid}/remove", async Task<NoContent> (
                Guid id, RemoveCatalogPostingRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
            {
                await commands.Send(CatalogPostingsMapper.ToCommand(id, body, user), ct);
                return TypedResults.NoContent();
            })
            .WithName("RemoveCatalogPosting")
            .WithSummary("Retirer une annonce signalée : elle ne revient pas")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
    }

    private static void MapSource(RouteGroupBuilder source)
    {
        source.MapGet("", async Task<Ok<JobSourceDetailReadModel>> (Guid id, IQueryDispatcher queries, CancellationToken ct) =>
                TypedResults.Ok(await queries.Send(new GetJobSourceQuery(id), ct)))
            .WithName("GetJobSource")
            .WithSummary("Une source et son contrôle");

        source.MapPut("/access", async Task<NoContent> (
                Guid id, ChangeJobSourceAccessRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
            {
                await commands.Send(JobSourceMapper.ToCommand(id, body, user), ct);
                return TypedResults.NoContent();
            })
            .WithName("ChangeJobSourceAccess")
            .WithSummary("L'adresse de la liste et le mode de lecture")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        source.MapPut("/terms", async Task<NoContent> (
                Guid id, ReviewJobSourceTermsRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
            {
                await commands.Send(JobSourceMapper.ToCommand(id, body, user), ct);
                return TypedResults.NoContent();
            })
            .WithName("ReviewJobSourceTerms")
            .WithSummary("Noter les conditions d'utilisation")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        source.MapPost("/discard", async Task<NoContent> (
                Guid id, DiscardJobSourceRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
            {
                await commands.Send(JobSourceMapper.ToCommand(id, body, user), ct);
                return TypedResults.NoContent();
            })
            .WithName("DiscardJobSource")
            .WithSummary("Écarter une source")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        source.MapPost("/reopen", async Task<NoContent> (
                Guid id, ReopenJobSourceRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
            {
                await commands.Send(JobSourceMapper.ToCommand(id, body, user), ct);
                return TypedResults.NoContent();
            })
            .WithName("ReopenJobSource")
            .WithSummary("Remettre à contrôler, avec l'accord écrit du site")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        source.MapPost("/robots-check", async Task<Ok<SaveJobSourceRobotsResponse>> (
                Guid id, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                    TypedResults.Ok(await commands.Send(JobSourceMapper.ToCheckRobots(id, user), ct)))
            .WithName("CheckJobSourceRobots")
            .WithSummary("Lire le robots.txt du site pour l'adresse de la liste")
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        source.MapPost("/trials", async Task<Results<Accepted<RequestJobSourceTrialResponse>, ProblemHttpResult>> (
                Guid id,
                [FromHeader(Name = IdempotencyKeys.HeaderName)] string? idempotencyKey,
                ICurrentUser user,
                ICommandDispatcher commands,
                CancellationToken ct) =>
            {
                if (!IdempotencyKeys.IsValid(idempotencyKey))
                {
                    return IdempotencyKeys.Missing();
                }

                var trial = await commands.Send(JobSourceMapper.ToTrial(id, idempotencyKey!, user), ct);
                return TypedResults.Accepted($"/api/v1/ai/jobs/{trial.JobId}", trial);
            })
            .WithName("RequestJobSourceTrial")
            .WithSummary("Essayer la source : sa liste et 5 annonces au plus, sans crédit")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        source.MapPost("/activate", async Task<NoContent> (Guid id, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
            {
                await commands.Send(JobSourceMapper.ToActivate(id, user), ct);
                return TypedResults.NoContent();
            })
            .WithName("ActivateJobSource")
            .WithSummary("Activer une source contrôlée et essayée")
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        source.MapPost("/stop", async Task<NoContent> (
                Guid id, StopJobSourceRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
            {
                await commands.Send(JobSourceMapper.ToCommand(id, body, user), ct);
                return TypedResults.NoContent();
            })
            .WithName("StopJobSource")
            .WithSummary("Arrêter une source active")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
    }
}