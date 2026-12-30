using CvIa.Application.Ai.Ports;
using CvIa.Application.JobOffers.Commands.SubmitJobOffer;
using CvIa.Application.JobSearches;
using CvIa.Application.JobSearches.Commands.ForgetSearchReasons;
using CvIa.Application.JobSearches.Commands.OpenFoundOffer;
using CvIa.Application.JobSearches.Commands.RequestJobSearch;
using CvIa.Application.JobSearches.Commands.SaveJobSearchResults;
using CvIa.Application.JobSearches.Jobs;
using CvIa.Application.JobSearches.Ports;
using CvIa.Application.JobSearches.Queries.GetJobSearchOptions;
using CvIa.Application.JobSearches.Queries.GetMyJobSearch;
using CvIa.Application.JobSearches.Queries.ListMyJobSearches;
using CvIa.Application.JobSearches.Subscribers;
using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.JobSearches;
using CvIa.Infrastructure.Ai.Jobs;
using CvIa.Infrastructure.JobSearches.Persistence;
using CvIa.Infrastructure.JobSearches.Providers;
using CvIa.Infrastructure.JobSearches.Readers;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.JobSearches;

internal static class JobSearchesServiceCollectionExtensions
{
    /// <summary>UC-096 : chercher des offres proches de son CV.</summary>
    public static IServiceCollection AddJobSearchesInfrastructure(this IServiceCollection services)
    {
        services.AddOptions<ApifyOptions>().BindConfiguration(ApifyOptions.SectionName).ValidateDataAnnotations().ValidateOnStart();
        services.AddHttpClient(ApifyClient.Name, ApifyClient.Configure)
            .RedactLoggedHeaders(["Authorization"])
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false });
        services.AddSingleton<ApifyClient>();
        services.AddSingleton<ApifyJobSearchProvider>();
        services.AddSingleton<ScriptedJobSearchProvider>();
        services.AddSingleton<UnavailableJobSearchProvider>();
        services.AddSingleton<IJobSearchProvider>(SelectProvider);

        services.AddScoped<IJobSearchRepository, EfJobSearchRepository>();
        services.AddScoped<IJobSearchCvReader, EfJobSearchCvReader>();
        services.AddScoped<JobSearchAvailability>();
        services.AddScoped<ICommandHandler<RequestJobSearchCommand, RequestJobSearchResponse>, RequestJobSearchHandler>();
        services.AddScoped<ICommandHandler<SaveJobSearchResultsCommand, SaveJobSearchResultsResponse>, SaveJobSearchResultsHandler>();
        services.AddScoped<ICommandHandler<OpenFoundOfferCommand, SubmitJobOfferResponse>, OpenFoundOfferHandler>();
        services.AddScoped<IAiJobExecutor, JobSearchExecutor>();
        services.AddScoped<ICommandHandler<ForgetSearchReasonsCommand, ForgetSearchReasonsResponse>, ForgetSearchReasonsHandler>();
        services.AddScoped<IIntegrationEventConsumer<GlobalCvDeleted>, WhenGlobalCvDeleted>();

        services.AddScoped<IMyJobSearchReader, SqlMyJobSearchReader>();
        services.AddScoped<IMyJobSearchesReader, SqlMyJobSearchesReader>();
        services.AddScoped<IQueryHandler<GetMyJobSearchQuery, JobSearchReadModel>, GetMyJobSearchHandler>();
        services.AddScoped<IQueryHandler<ListMyJobSearchesQuery, IReadOnlyList<JobSearchSummary>>, ListMyJobSearchesHandler>();
        services.AddScoped<IQueryHandler<GetJobSearchOptionsQuery, JobSearchOptionsReadModel>, GetJobSearchOptionsHandler>();
        return services;
    }

    /// <summary>Apify si un jeton est réglé, sinon la recherche scriptée (Development, Test), sinon rien.</summary>
    private static IJobSearchProvider SelectProvider(IServiceProvider provider) =>
        !string.IsNullOrWhiteSpace(provider.GetRequiredService<IOptions<ApifyOptions>>().Value.Token)
            ? provider.GetRequiredService<ApifyJobSearchProvider>()
            : provider.GetRequiredService<IOptions<AiJobOptions>>().Value.EnableScriptedAssistant
                ? provider.GetRequiredService<ScriptedJobSearchProvider>()
                : provider.GetRequiredService<UnavailableJobSearchProvider>();
}