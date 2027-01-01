using CvIa.Application.Ai.Ports;
using CvIa.Application.JobOffers.Commands.CorrectJobOfferSheet;
using CvIa.Application.JobOffers.Commands.SaveJobOfferSheet;
using CvIa.Application.JobOffers.Commands.SubmitFoundJobOffer;
using CvIa.Application.JobOffers.Commands.SubmitJobOffer;
using CvIa.Application.JobOffers.Commands.SubmitJobOfferLink;
using CvIa.Application.JobOffers.Jobs;
using CvIa.Application.JobOffers.Ports;
using CvIa.Application.JobOffers.Queries.GetMyJobOffer;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.JobOffers;
using CvIa.Infrastructure.Ai.Jobs;
using CvIa.Infrastructure.Cv;
using CvIa.Infrastructure.Cv.Assistant;
using CvIa.Infrastructure.JobOffers.Persistence;
using CvIa.Infrastructure.JobOffers.Readers;
using CvIa.Infrastructure.JobOffers.Reading;

using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.JobOffers;

internal static class JobOffersServiceCollectionExtensions
{
    /// <summary>UC-050 à UC-054 : offres données par texte, image ou lien, lues en tâche de fond, puis corrigées.</summary>
    public static IServiceCollection AddJobOffersInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IJobOfferRepository, EfJobOfferRepository>();
        services.AddScoped<IJobOfferLinkReadingRepository, EfJobOfferLinkReadingRepository>();
        services.AddHttpClient(HttpJobOfferPageFetcher.ClientName, HttpJobOfferPageFetcher.Configure)
            .ConfigurePrimaryHttpMessageHandler(HttpJobOfferPageFetcher.CreateHandler)
            // L'adresse donnée par un candidat ne va pas aux journaux.
            .RemoveAllLoggers();
        services.AddSingleton<IJobOfferPageFetcher, HttpJobOfferPageFetcher>();
        services.AddSingleton<ScriptedJobOfferReader>();
        services.AddSingleton<UnavailableJobOfferReader>();
        services.AddSingleton<IJobOfferReader>(SelectReader);
        services.AddSingleton(new PromptFamily(PromptFamily.JobOfferReader, [PromptVersion.AsWritten(JobOfferReaderPrompts.Version)]));

        services.AddScoped<ICommandHandler<SubmitJobOfferCommand, SubmitJobOfferResponse>, SubmitJobOfferHandler>();
        services.AddScoped<ICommandHandler<SubmitJobOfferLinkCommand, SubmitJobOfferResponse>, SubmitJobOfferLinkHandler>();
        services.AddScoped<ICommandHandler<SubmitFoundJobOfferCommand, SubmitJobOfferResponse>, SubmitFoundJobOfferHandler>();
        services.AddScoped<ICommandHandler<SaveJobOfferSheetCommand, SaveJobOfferSheetResponse>, SaveJobOfferSheetHandler>();
        services.AddScoped<ICommandHandler<CorrectJobOfferSheetCommand, CorrectJobOfferSheetResponse>, CorrectJobOfferSheetHandler>();
        services.AddScoped<IAiJobExecutor, JobOfferReadExecutor>();

        services.AddScoped<IMyJobOfferReader, SqlMyJobOfferReader>();
        services.AddScoped<IQueryHandler<GetMyJobOfferQuery, JobOfferReadModel>, GetMyJobOfferHandler>();
        return services;
    }

    /// <summary>Même choix que l'assistant CV : Gemini si une clé est configurée, sinon le lecteur scripté (Development, Test), sinon indisponible.</summary>
    private static IJobOfferReader SelectReader(IServiceProvider provider)
    {
        var gemini = provider.GetRequiredService<IOptions<GeminiOptions>>().Value;
        if (CvServiceCollectionExtensions.GeminiClient(gemini) is { } client)
        {
            return new ChatClientJobOfferReader(client.AsIChatClient(gemini.Model), gemini.Model, provider.GetRequiredService<IAiCallLog>(), provider.GetRequiredService<IActivePrompts>(), provider.GetRequiredService<ILogger<ChatClientJobOfferReader>>());
        }

        return provider.GetRequiredService<IOptions<AiJobOptions>>().Value.EnableScriptedAssistant
            ? new ReportedJobOfferReader(provider.GetRequiredService<ScriptedJobOfferReader>(), provider.GetRequiredService<IAiCallLog>(), provider.GetRequiredService<IActivePrompts>())
            : provider.GetRequiredService<UnavailableJobOfferReader>();
    }
}