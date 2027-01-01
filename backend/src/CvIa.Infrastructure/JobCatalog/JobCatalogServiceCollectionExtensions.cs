using CvIa.Application.Ai.Ports;
using CvIa.Application.JobCatalog;
using CvIa.Application.JobCatalog.Commands.ActivateJobSource;
using CvIa.Application.JobCatalog.Commands.AssessCountry;
using CvIa.Application.JobCatalog.Commands.ChangeJobSourceAccess;
using CvIa.Application.JobCatalog.Commands.CheckJobSourceRobots;
using CvIa.Application.JobCatalog.Commands.CloseSourcePage;
using CvIa.Application.JobCatalog.Commands.CompleteSourceReading;
using CvIa.Application.JobCatalog.Commands.DiscardJobSource;
using CvIa.Application.JobCatalog.Commands.DiscardRefusingSource;
using CvIa.Application.JobCatalog.Commands.ImportJobSources;
using CvIa.Application.JobCatalog.Commands.LearnTrades;
using CvIa.Application.JobCatalog.Commands.MarkSourceBroken;
using CvIa.Application.JobCatalog.Commands.MergeTranslation;
using CvIa.Application.JobCatalog.Commands.OpenSourceReading;
using CvIa.Application.JobCatalog.Commands.RemoveCatalogPosting;
using CvIa.Application.JobCatalog.Commands.ReopenJobSource;
using CvIa.Application.JobCatalog.Commands.RequestJobSourceTrial;
using CvIa.Application.JobCatalog.Commands.ReviewJobSourceTerms;
using CvIa.Application.JobCatalog.Commands.SaveJobSourceRobots;
using CvIa.Application.JobCatalog.Commands.SaveJobSourceTrial;
using CvIa.Application.JobCatalog.Commands.SaveSourceList;
using CvIa.Application.JobCatalog.Commands.SaveSourcePage;
using CvIa.Application.JobCatalog.Commands.SeedDemoFollowUp;
using CvIa.Application.JobCatalog.Commands.SeedDemoJobSourceChecks;
using CvIa.Application.JobCatalog.Commands.SeedDemoJobSources;
using CvIa.Application.JobCatalog.Commands.SeedDemoJobSourceTrials;
using CvIa.Application.JobCatalog.Commands.SeedDemoNight;
using CvIa.Application.JobCatalog.Commands.SeedTrades;
using CvIa.Application.JobCatalog.Commands.StopJobSource;
using CvIa.Application.JobCatalog.Commands.SweepCatalog;
using CvIa.Application.JobCatalog.Jobs;
using CvIa.Application.JobCatalog.Night;
using CvIa.Application.JobCatalog.Ports;
using CvIa.Application.JobCatalog.Queries.GetJobCatalogOverview;
using CvIa.Application.JobCatalog.Queries.GetJobSearchMonth;
using CvIa.Application.JobCatalog.Queries.GetJobSource;
using CvIa.Application.JobCatalog.Queries.ListJobSources;
using CvIa.Application.JobCatalog.Queries.SearchCatalogPostings;
using CvIa.Application.JobCatalog.Subscribers;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.JobCatalog;
using CvIa.Infrastructure.Ai.Jobs;
using CvIa.Infrastructure.Cv;
using CvIa.Infrastructure.Cv.Assistant;
using CvIa.Infrastructure.JobCatalog.Files;
using CvIa.Infrastructure.JobCatalog.Night;
using CvIa.Infrastructure.JobCatalog.Persistence;
using CvIa.Infrastructure.JobCatalog.Readers;
using CvIa.Infrastructure.JobCatalog.Reading;
using CvIa.Infrastructure.JobCatalog.Trades;
using CvIa.Infrastructure.Shared.PublicWeb;

using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.JobCatalog;

internal static class JobCatalogServiceCollectionExtensions
{
    public static IServiceCollection AddJobCatalogInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IPreparedCountryRepository, EfPreparedCountryRepository>();
        services.AddScoped<IJobSourceRepository, EfJobSourceRepository>();
        services.AddSingleton<ISourceListFile, SourceListFile>();
        services.AddScoped<JobSourceImporter>();
        services.AddScoped<ICommandHandler<ImportJobSourcesCommand, ImportJobSourcesResponse>, ImportJobSourcesHandler>();
        services.AddScoped<ICommandHandler<SeedDemoJobSourcesCommand, SeedDemoJobSourcesResponse>, SeedDemoJobSourcesHandler>();

        services.AddScoped<ICommandHandler<ChangeJobSourceAccessCommand, ChangeJobSourceAccessResponse>, ChangeJobSourceAccessHandler>();
        services.AddScoped<ICommandHandler<ReviewJobSourceTermsCommand, ReviewJobSourceTermsResponse>, ReviewJobSourceTermsHandler>();
        services.AddScoped<ICommandHandler<DiscardJobSourceCommand, DiscardJobSourceResponse>, DiscardJobSourceHandler>();
        services.AddScoped<ICommandHandler<ReopenJobSourceCommand, ReopenJobSourceResponse>, ReopenJobSourceHandler>();
        services.AddScoped<ICommandHandler<SaveJobSourceRobotsCommand, SaveJobSourceRobotsResponse>, SaveJobSourceRobotsHandler>();
        services.AddScoped<ICommandHandler<CheckJobSourceRobotsCommand, SaveJobSourceRobotsResponse>, CheckJobSourceRobotsHandler>();
        services.AddScoped<ICommandHandler<SeedDemoJobSourceChecksCommand, SeedDemoJobSourceChecksResponse>, SeedDemoJobSourceChecksHandler>();

        services.AddSingleton<ITradeSeedFile, EmbeddedTradeSeedFile>();
        services.AddScoped<ITradeRepository, EfTradeRepository>();
        services.AddScoped<ITradeNames, EfTradeNamesReader>();
        services.AddScoped<ICommandHandler<SeedTradesCommand, SeedTradesResponse>, SeedTradesHandler>();

        services.AddOptions<JobCatalogOptions>()
            .BindConfiguration(JobCatalogOptions.SectionName)
            .ValidateDataAnnotations()
            .Validate(
                o => JobCatalogOptions.IsValidContact(o.Contact),
                "JobCatalog:Contact : une adresse e-mail ou une page https, sans espace ni parenthèse.")
            .Validate(o => JobCatalogOptions.IsKnownZone(o.TimeZone), "JobCatalog:TimeZone : fuseau inconnu.")
            .Validate(o => o.StartHour < o.EndHour, "JobCatalog : StartHour doit précéder EndHour.")
            .ValidateOnStart();
        services.AddSingleton(provider =>
        {
            var options = provider.GetRequiredService<IOptions<JobCatalogOptions>>().Value;
            return new JobCatalogLimits(
                TimeSpan.FromSeconds(options.TrialMaxSeconds), options.MaxTrialsPerDay, options.MinActiveSources,
                options.MinOpenPostings, options.MaxAiReadingsPerNight, options.TimeZone);
        });
        services.AddSingleton(provider => provider.GetRequiredService<IOptions<JobCatalogOptions>>().Value.Schedule());
        services.AddHttpClient(PublicWebClient.ClientName, (provider, client) =>
                PublicWebClient.Configure(client, provider.GetRequiredService<IOptions<JobCatalogOptions>>().Value.Contact))
            .ConfigurePrimaryHttpMessageHandler(PrimaryHandler)
            // L'adresse d'un site, et ce qu'elle porte, ne va pas aux journaux.
            .RemoveAllLoggers();
        services.AddSingleton<PublicWebClient>();
        services.AddSingleton<IRobotsFile, PublicRobotsFile>();

        // UC-120 et UC-119 R10 : les lecteurs par mode, la page d'annonce et l'essai.
        services.AddScoped<SiteVisit>();
        services.AddScoped<ISiteCourtesy>(provider => provider.GetRequiredService<SiteVisit>());
        services.AddScoped<PostingAnalyzer>();
        services.AddScoped<ISourceListReader, HtmlListReader>();
        services.AddScoped<ISourceListReader, RssListReader>();
        services.AddScoped<ISourceListReader, SitemapListReader>();
        services.AddScoped<ISourceListReader, ApiListReader>();
        services.AddScoped<IPostingPage, PostingPageReader>();
        services.AddSingleton<IPostingAssistant>(SelectAssistant);
        services.AddSingleton(new PromptFamily(PromptFamily.PostingReader, [PromptVersion.AsWritten(PostingAssistantPrompts.Version)]));

        services.AddScoped<IJobSourceTrialRepository, EfJobSourceTrialRepository>();
        services.AddScoped<IDemoAdmin, EfDemoAdmin>();
        services.AddScoped<ICommandHandler<RequestJobSourceTrialCommand, RequestJobSourceTrialResponse>, RequestJobSourceTrialHandler>();
        services.AddScoped<ICommandHandler<SaveJobSourceTrialCommand, SaveJobSourceTrialResponse>, SaveJobSourceTrialHandler>();
        services.AddScoped<ICommandHandler<ActivateJobSourceCommand, ActivateJobSourceResponse>, ActivateJobSourceHandler>();
        services.AddScoped<ICommandHandler<StopJobSourceCommand, StopJobSourceResponse>, StopJobSourceHandler>();
        services.AddScoped<ICommandHandler<SeedDemoJobSourceTrialsCommand, SeedDemoJobSourceTrialsResponse>, SeedDemoJobSourceTrialsHandler>();
        services.AddScoped<ICommandHandler<SeedDemoNightCommand, SeedDemoNightResponse>, SeedDemoNightHandler>();
        services.AddScoped<IAiJobExecutor, JobSourceTrialExecutor>();

        // UC-120 : le passage de nuit.
        services.AddScoped<ISourceReadingRepository, EfSourceReadingRepository>();
        services.AddScoped<ICatalogPostingRepository, EfCatalogPostingRepository>();
        services.AddScoped<INightWork, SqlNightWork>();
        services.AddScoped<ICommandHandler<OpenSourceReadingCommand, OpenSourceReadingResponse>, OpenSourceReadingHandler>();
        services.AddScoped<ICommandHandler<SaveSourceListCommand, SaveSourceListResponse>, SaveSourceListHandler>();
        services.AddScoped<ICommandHandler<SaveSourcePageCommand, SaveSourcePageResponse>, SaveSourcePageHandler>();
        services.AddScoped<ICommandHandler<CompleteSourceReadingCommand, CompleteSourceReadingResponse>, CompleteSourceReadingHandler>();
        services.AddScoped<ICommandHandler<DiscardRefusingSourceCommand, DiscardRefusingSourceResponse>, DiscardRefusingSourceHandler>();
        services.AddScoped<ICommandHandler<LearnTradesCommand, LearnTradesResponse>, LearnTradesHandler>();
        services.AddScoped<NightSourceListing>();
        services.AddScoped<NightSourcePages>();
        services.AddScoped<NightTrades>();
        services.AddScoped<NightRefusals>();
        services.AddScoped<NightMissingPages>();
        services.AddScoped<NightUpkeep>();

        // UC-119 R12 à R14, UC-120 R9 à R13 : la vie des annonces et le rapport du matin.
        services.AddScoped<ICatalogUpkeep, EfCatalogUpkeep>();
        services.AddScoped<CountryReadiness>();
        services.AddScoped<IDomainEventSubscriber<JobSourceDiscarded>, WhenJobSourceDiscarded>();
        services.AddScoped<IPublishedPostingRepository, EfPublishedPostingRepository>();
        services.AddScoped<ICommandHandler<SweepCatalogCommand, SweepCatalogResponse>, SweepCatalogHandler>();
        services.AddScoped<ICommandHandler<MergeTranslationCommand, MergeTranslationResponse>, MergeTranslationHandler>();
        services.AddScoped<ICommandHandler<CloseSourcePageCommand, CloseSourcePageResponse>, CloseSourcePageHandler>();
        services.AddScoped<ICommandHandler<MarkSourceBrokenCommand, MarkSourceBrokenResponse>, MarkSourceBrokenHandler>();
        services.AddScoped<ICommandHandler<AssessCountryCommand, AssessCountryResponse>, AssessCountryHandler>();
        services.AddScoped<ICommandHandler<RemoveCatalogPostingCommand, RemoveCatalogPostingResponse>, RemoveCatalogPostingHandler>();
        services.AddScoped<ISourceFiguresReader, SqlSourceFiguresReader>();
        services.AddScoped<ISearchCatalogPostingsReader, SqlSearchCatalogPostingsReader>();
        services.AddScoped<IQueryHandler<SearchCatalogPostingsQuery, CatalogPostingsReadModel>, SearchCatalogPostingsHandler>();
        services.AddSingleton<NightRunner>();
        services.AddSingleton<INightPass>(provider => provider.GetRequiredService<NightRunner>());
        services.AddHostedService<NightPass>();

        services.AddScoped<IGetJobSourceReader, SqlGetJobSourceReader>();
        services.AddScoped<IQueryHandler<GetJobSourceQuery, JobSourceDetailReadModel>, GetJobSourceHandler>();
        services.AddScoped<IGetJobCatalogOverviewReader, SqlGetJobCatalogOverviewReader>();
        services.AddScoped<IQueryHandler<GetJobCatalogOverviewQuery, JobCatalogOverviewReadModel>, GetJobCatalogOverviewHandler>();
        services.AddScoped<IGetJobSearchMonthReader, SqlGetJobSearchMonthReader>();
        services.AddScoped<IQueryHandler<GetJobSearchMonthQuery, JobSearchMonthReadModel>, GetJobSearchMonthHandler>();
        services.AddScoped<ICommandHandler<SeedDemoFollowUpCommand, SeedDemoFollowUpResponse>, SeedDemoFollowUpHandler>();
        services.AddScoped<IListJobSourcesReader, SqlListJobSourcesReader>();
        services.AddScoped<IQueryHandler<ListJobSourcesQuery, JobSourcesReadModel>, ListJobSourcesHandler>();
        return services;
    }

    // Les sites inventés de la démonstration, sans réseau, en Development et Test seulement.
    private static HttpMessageHandler PrimaryHandler(IServiceProvider provider) =>
        provider.GetRequiredService<IOptions<AiJobOptions>>().Value.EnableScriptedAssistant
        && !provider.GetRequiredService<IHostEnvironment>().IsProduction()
            ? new ScriptedSite(PublicWebHandler.Create())
            : PublicWebHandler.Create();

    /// <summary>Même choix que les autres lecteurs : Gemini si une clé est configurée, sinon le scripté, sinon indisponible.</summary>
    private static IPostingAssistant SelectAssistant(IServiceProvider provider)
    {
        var gemini = provider.GetRequiredService<IOptions<GeminiOptions>>().Value;
        if (CvServiceCollectionExtensions.GeminiClient(gemini) is { } client)
        {
            return new ChatClientPostingAssistant(
                client.AsIChatClient(gemini.Model), gemini.Model, provider.GetRequiredService<IAiCallLog>(),
                provider.GetRequiredService<IActivePrompts>(), provider.GetRequiredService<ILogger<ChatClientPostingAssistant>>());
        }

        return provider.GetRequiredService<IOptions<AiJobOptions>>().Value.EnableScriptedAssistant
            ? new ScriptedPostingAssistant(provider.GetRequiredService<IAiCallLog>(), provider.GetRequiredService<IActivePrompts>())
            : new UnavailablePostingAssistant();
    }
}