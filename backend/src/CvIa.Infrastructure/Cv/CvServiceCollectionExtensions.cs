using CvIa.Application.Ai;
using CvIa.Application.Ai.Commands.ActivatePromptVersion;
using CvIa.Application.Ai.Commands.CompleteAiJob;
using CvIa.Application.Ai.Commands.FailAiJob;
using CvIa.Application.Ai.Commands.RecordAiCall;
using CvIa.Application.Ai.Commands.RequestAiJob;
using CvIa.Application.Ai.Ports;
using CvIa.Application.Ai.Queries.GetMyAiJob;
using CvIa.Application.Cv;
using CvIa.Application.Cv.Commands.AnswerOfferQuestions;
using CvIa.Application.Cv.Commands.ChooseCvPhoto;
using CvIa.Application.Cv.Commands.CompleteCvDraft;
using CvIa.Application.Cv.Commands.ConfirmCvImport;
using CvIa.Application.Cv.Commands.CreateGlobalCv;
using CvIa.Application.Cv.Commands.CreateGlobalCvFromDraft;
using CvIa.Application.Cv.Commands.DeleteCvPhoto;
using CvIa.Application.Cv.Commands.DeleteGlobalCv;
using CvIa.Application.Cv.Commands.DeleteTailoredCv;
using CvIa.Application.Cv.Commands.DuplicateTailoredCv;
using CvIa.Application.Cv.Commands.EditCoverLetter;
using CvIa.Application.Cv.Commands.EditGlobalCv;
using CvIa.Application.Cv.Commands.EditTailoredCv;
using CvIa.Application.Cv.Commands.RenameTailoredCv;
using CvIa.Application.Cv.Commands.RequestCoverLetter;
using CvIa.Application.Cv.Commands.RequestCvImprovement;
using CvIa.Application.Cv.Commands.RequestCvTranslation;
using CvIa.Application.Cv.Commands.RequestGlobalCvScore;
using CvIa.Application.Cv.Commands.RequestOfferComparison;
using CvIa.Application.Cv.Commands.RequestPhotoRetouch;
using CvIa.Application.Cv.Commands.RequestTailoredCv;
using CvIa.Application.Cv.Commands.RequestTailoredCvFromDraft;
using CvIa.Application.Cv.Commands.RequestTailoredCvScore;
using CvIa.Application.Cv.Commands.RestoreCoverLetterVersion;
using CvIa.Application.Cv.Commands.RestoreTailoredCvVersion;
using CvIa.Application.Cv.Commands.RewriteText;
using CvIa.Application.Cv.Commands.SaveCoverLetter;
using CvIa.Application.Cv.Commands.SaveCvDraft;
using CvIa.Application.Cv.Commands.SaveCvImport;
using CvIa.Application.Cv.Commands.SaveCvImprovement;
using CvIa.Application.Cv.Commands.SaveCvPhoto;
using CvIa.Application.Cv.Commands.SaveGlobalCvScore;
using CvIa.Application.Cv.Commands.SaveJobChoices;
using CvIa.Application.Cv.Commands.SaveOfferComparison;
using CvIa.Application.Cv.Commands.SaveOfferGrid;
using CvIa.Application.Cv.Commands.SavePhotoRetouch;
using CvIa.Application.Cv.Commands.SaveTailoredCv;
using CvIa.Application.Cv.Commands.SaveTailoredCvScore;
using CvIa.Application.Cv.Commands.SaveTailoringProgress;
using CvIa.Application.Cv.Commands.StartCvImport;
using CvIa.Application.Cv.Commands.SuggestJobChoices;
using CvIa.Application.Cv.Commands.TranscribeAudio;
using CvIa.Application.Cv.Commands.UpdateTailoredCvs;
using CvIa.Application.Cv.Commands.UploadCvPhoto;
using CvIa.Application.Cv.Jobs;
using CvIa.Application.Cv.Ports;
using CvIa.Application.Cv.Queries.GetMyCoverLetter;
using CvIa.Application.Cv.Queries.GetMyCvChoices;
using CvIa.Application.Cv.Queries.GetMyCvDraft;
using CvIa.Application.Cv.Queries.GetMyCvImport;
using CvIa.Application.Cv.Queries.GetMyCvImprovement;
using CvIa.Application.Cv.Queries.GetMyCvPhoto;
using CvIa.Application.Cv.Queries.GetMyCvPhotoImage;
using CvIa.Application.Cv.Queries.GetMyGlobalCv;
using CvIa.Application.Cv.Queries.GetMyGlobalCvScore;
using CvIa.Application.Cv.Queries.GetMyOfferComparison;
using CvIa.Application.Cv.Queries.GetMyTailoredCv;
using CvIa.Application.Cv.Queries.GetMyTailoredCvScore;
using CvIa.Application.Cv.Queries.HasCvPhoto;
using CvIa.Application.Cv.Queries.HasGlobalCv;
using CvIa.Application.Cv.Queries.ListMyCvVersions;
using CvIa.Application.Cv.Queries.ListMyTailoredCvs;
using CvIa.Application.Cv.Queries.ListMyTailoredCvUpdates;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Cv;
using CvIa.Infrastructure.Ai.Calls;
using CvIa.Infrastructure.Ai.Jobs;
using CvIa.Infrastructure.Ai.Persistence;
using CvIa.Infrastructure.Ai.Readers;
using CvIa.Infrastructure.Cv.Assistant;
using CvIa.Infrastructure.Cv.Files;
using CvIa.Infrastructure.Cv.Persistence;
using CvIa.Infrastructure.Cv.Readers;

using Google.GenAI;
using Google.GenAI.Types;

using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.Cv;

internal static class CvServiceCollectionExtensions
{
    /// <summary>Les tâches IA (module <c>Ai</c>) : demande, fin, lecture du statut, worker.</summary>
    public static IServiceCollection AddAiInfrastructure(this IServiceCollection services)
    {
        services.AddOptions<AiJobOptions>().BindConfiguration(AiJobOptions.SectionName).ValidateDataAnnotations().ValidateOnStart();
        services.AddSingleton<IValidateOptions<AiJobOptions>, AiJobOptionsValidator>();
        services.AddScoped<IAiJobRepository, EfAiJobRepository>();
        services.AddScoped<ICommandHandler<RequestAiJobCommand, RequestAiJobResponse>, RequestAiJobHandler>();
        services.AddScoped<ICommandHandler<CompleteAiJobCommand, CompleteAiJobResponse>, CompleteAiJobHandler>();
        services.AddScoped<ICommandHandler<FailAiJobCommand, FailAiJobResponse>, FailAiJobHandler>();
        services.AddScoped<IMyAiJobReader, SqlMyAiJobReader>();
        services.AddScoped<IQueryHandler<GetMyAiJobQuery, AiJobReadModel>, GetMyAiJobHandler>();
        services.AddSingleton<AiJobRunner>();

        // UC-082 : le coût de chaque appel au modèle.
        services.AddSingleton<AiCallContext>();
        services.AddSingleton<IAiCallLog, DispatchingAiCallLog>();
        services.AddScoped<IAiCallRepository, EfAiCallRepository>();
        services.AddScoped<IAiModelPrices, EfAiCallRepository>();
        services.AddScoped<ICommandHandler<RecordAiCallCommand, RecordAiCallResponse>, RecordAiCallHandler>();

        // UC-084 : les versions livrées et celle choisie.
        services.AddSingleton(new PromptFamily(PromptFamily.CvAssistant, [PromptVersion.AsWritten(CvAssistantPrompts.Version)]));
        services.AddSingleton(new PromptFamily(PromptFamily.PhotoRetouch, [PromptVersion.AsWritten(GeminiPhotoRetoucher.Version)]));
        services.AddSingleton<IActivePrompts, ActivePrompts>();
        services.AddScoped<IActivePromptVersionRepository, EfActivePromptVersionRepository>();
        services.AddScoped<ICommandHandler<ActivatePromptVersionCommand, ActivatePromptVersionResponse>, ActivatePromptVersionHandler>();
        services.AddHostedService<AiJobWorker>();
        return services;
    }

    /// <summary>UC-031 à UC-036 : CV global, brouillon, import, assistant.</summary>
    public static IServiceCollection AddCvInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IGlobalCvRepository, EfGlobalCvRepository>();
        services.AddScoped<ICvDraftRepository, EfCvDraftRepository>();
        services.AddScoped<ICvImportRepository, EfCvImportRepository>();
        services.AddScoped<ICvImprovementRepository, EfCvImprovementRepository>();

        services.AddOptions<GeminiOptions>().BindConfiguration(GeminiOptions.SectionName).ValidateDataAnnotations().ValidateOnStart();
        services.AddSingleton<ScriptedCvAssistant>();
        services.AddSingleton<UnavailableCvAssistant>();
        services.AddSingleton<ICvAssistant>(SelectAssistant);
        services.AddSingleton<ICvFileReader, CvFileReader>();

        services.AddScoped<ICommandHandler<SaveCvDraftCommand, SaveCvDraftResponse>, SaveCvDraftHandler>();
        services.AddScoped<ICommandHandler<CreateGlobalCvCommand, CreateGlobalCvResponse>, CreateGlobalCvHandler>();
        services.AddScoped<ICvChoicesReader, EfCvChoicesReader>();
        services.AddScoped<IQueryHandler<GetMyCvChoicesQuery, CvChoicesReadModel>, GetMyCvChoicesHandler>();
        services.AddScoped<IJobChoicesRepository, EfJobChoicesRepository>();
        services.AddScoped<ICommandHandler<SuggestJobChoicesCommand, SuggestJobChoicesResponse>, SuggestJobChoicesHandler>();
        services.AddScoped<ICommandHandler<SaveJobChoicesCommand, SaveJobChoicesResponse>, SaveJobChoicesHandler>();
        services.AddScoped<ICommandHandler<CompleteCvDraftCommand, CompleteCvDraftResponse>, CompleteCvDraftHandler>();
        services.AddScoped<ICommandHandler<CreateGlobalCvFromDraftCommand, CreateGlobalCvFromDraftResponse>, CreateGlobalCvFromDraftHandler>();
        services.AddScoped<ICommandHandler<StartCvImportCommand, StartCvImportResponse>, StartCvImportHandler>();
        services.AddScoped<ICommandHandler<SaveCvImportCommand, SaveCvImportResponse>, SaveCvImportHandler>();
        services.AddScoped<ICommandHandler<ConfirmCvImportCommand, ConfirmCvImportResponse>, ConfirmCvImportHandler>();
        services.AddScoped<ICommandHandler<EditGlobalCvCommand, EditGlobalCvResponse>, EditGlobalCvHandler>();
        services.AddScoped<ICommandHandler<DeleteGlobalCvCommand, DeleteGlobalCvResponse>, DeleteGlobalCvHandler>();
        services.AddScoped<ICommandHandler<RewriteTextCommand, RewriteTextResponse>, RewriteTextHandler>();
        services.AddScoped<ICommandHandler<TranscribeAudioCommand, TranscribeAudioResponse>, TranscribeAudioHandler>();
        services.AddScoped<IAiJobExecutor, CvImportExecutor>();
        services.AddScoped<IAiJobExecutor, CvComposeExecutor>();
        services.AddScoped<ICommandHandler<RequestCvImprovementCommand, RequestCvImprovementResponse>, RequestCvImprovementHandler>();
        services.AddScoped<ICommandHandler<SaveCvImprovementCommand, SaveCvImprovementResponse>, SaveCvImprovementHandler>();
        services.AddScoped<IAiJobExecutor, CvImproveExecutor>();

        services.AddScoped<IMyGlobalCvReader, EfMyGlobalCvReader>();
        services.AddScoped<IQueryHandler<GetMyGlobalCvQuery, GlobalCvReadModel>, GetMyGlobalCvHandler>();
        services.AddScoped<IMyCvDraftReader, EfMyCvDraftReader>();
        services.AddScoped<IQueryHandler<GetMyCvDraftQuery, CvDraftReadModel>, GetMyCvDraftHandler>();
        services.AddScoped<IMyCvImportReader, EfMyCvImportReader>();
        services.AddScoped<IQueryHandler<GetMyCvImportQuery, CvImportReadModel>, GetMyCvImportHandler>();
        services.AddScoped<IMyCvImprovementReader, EfMyCvImprovementReader>();
        services.AddScoped<IQueryHandler<GetMyCvImprovementQuery, CvImprovementReadModel>, GetMyCvImprovementHandler>();
        return services.AddCvPhoto().AddTailoredCvs().AddCvScores();
    }

    /// <summary>UC-060 à UC-069 : les offres comparées au CV, les CV adaptés, leurs versions et leur lettre.</summary>
    private static IServiceCollection AddTailoredCvs(this IServiceCollection services)
    {
        services.AddScoped<ITailoredCvRepository, EfTailoredCvRepository>();
        services.AddScoped<ICommandHandler<RequestTailoredCvCommand, RequestTailoredCvResponse>, RequestTailoredCvHandler>();
        services.AddScoped<ICommandHandler<SaveTailoredCvCommand, SaveTailoredCvResponse>, SaveTailoredCvHandler>();
        services.AddScoped<ICommandHandler<RenameTailoredCvCommand, RenameTailoredCvResponse>, RenameTailoredCvHandler>();
        services.AddScoped<ICommandHandler<DuplicateTailoredCvCommand, DuplicateTailoredCvResponse>, DuplicateTailoredCvHandler>();
        services.AddScoped<ICommandHandler<DeleteTailoredCvCommand, DeleteTailoredCvResponse>, DeleteTailoredCvHandler>();
        services.AddScoped<ICommandHandler<RequestTailoredCvFromDraftCommand, RequestTailoredCvFromDraftResponse>, RequestTailoredCvFromDraftHandler>();
        services.AddScoped<ICommandHandler<EditTailoredCvCommand, EditTailoredCvResponse>, EditTailoredCvHandler>();
        services.AddScoped<ICommandHandler<RestoreTailoredCvVersionCommand, RestoreTailoredCvVersionResponse>, RestoreTailoredCvVersionHandler>();
        services.AddScoped<ICommandHandler<UpdateTailoredCvsCommand, UpdateTailoredCvsResponse>, UpdateTailoredCvsHandler>();
        services.AddScoped<CvTailoring>();
        services.AddScoped<ICommandHandler<SaveTailoringProgressCommand, SaveTailoringProgressResponse>, SaveTailoringProgressHandler>();
        services.AddScoped<IOfferComparisonRepository, EfOfferComparisonRepository>();
        services.AddScoped<ICommandHandler<RequestOfferComparisonCommand, RequestOfferComparisonResponse>, RequestOfferComparisonHandler>();
        services.AddScoped<ICommandHandler<SaveOfferComparisonCommand, SaveOfferComparisonResponse>, SaveOfferComparisonHandler>();
        services.AddScoped<ICommandHandler<AnswerOfferQuestionsCommand, AnswerOfferQuestionsResponse>, AnswerOfferQuestionsHandler>();
        services.AddScoped<IAiJobExecutor, OfferCompareExecutor>();
        services.AddScoped<IMyOfferComparisonReader, SqlMyOfferComparisonReader>();
        services.AddScoped<IQueryHandler<GetMyOfferComparisonQuery, OfferComparisonReadModel>, GetMyOfferComparisonHandler>();
        services.AddScoped<IAiJobExecutor, CvTailorExecutor>();
        services.AddScoped<IAiJobExecutor, CvComposeTailorExecutor>();
        services.AddScoped<ICommandHandler<RequestCvTranslationCommand, RequestCvTranslationResponse>, RequestCvTranslationHandler>();
        services.AddScoped<IAiJobExecutor, CvTranslateExecutor>();

        services.AddScoped<ICoverLetterRepository, EfCoverLetterRepository>();
        services.AddScoped<ICommandHandler<RequestCoverLetterCommand, RequestCoverLetterResponse>, RequestCoverLetterHandler>();
        services.AddScoped<ICommandHandler<SaveCoverLetterCommand, SaveCoverLetterResponse>, SaveCoverLetterHandler>();
        services.AddScoped<ICommandHandler<EditCoverLetterCommand, EditCoverLetterResponse>, EditCoverLetterHandler>();
        services.AddScoped<ICommandHandler<RestoreCoverLetterVersionCommand, RestoreCoverLetterVersionResponse>, RestoreCoverLetterVersionHandler>();
        services.AddScoped<IAiJobExecutor, CoverLetterExecutor>();

        services.AddScoped<IMyTailoredCvReader, SqlMyTailoredCvReader>();
        services.AddScoped<IMyTailoredCvsReader, SqlMyTailoredCvsReader>();
        services.AddScoped<IQueryHandler<GetMyTailoredCvQuery, TailoredCvReadModel>, GetMyTailoredCvHandler>();
        services.AddScoped<IQueryHandler<ListMyTailoredCvsQuery, IReadOnlyList<TailoredCvSummary>>, ListMyTailoredCvsHandler>();
        services.AddScoped<IMyCoverLetterReader, SqlMyCoverLetterReader>();
        services.AddScoped<IMyCvVersionsReader, SqlMyCvVersionsReader>();
        services.AddScoped<IMyTailoredCvDocumentsReader, SqlMyTailoredCvDocumentsReader>();
        services.AddScoped<IQueryHandler<GetMyCoverLetterQuery, CoverLetterReadModel>, GetMyCoverLetterHandler>();
        services.AddScoped<IQueryHandler<ListMyCvVersionsQuery, IReadOnlyList<CvVersionSummary>>, ListMyCvVersionsHandler>();
        services.AddScoped<IQueryHandler<ListMyTailoredCvUpdatesQuery, IReadOnlyList<TailoredCvSummary>>, ListMyTailoredCvUpdatesHandler>();
        return services;
    }

    /// <summary>UC-094 et UC-095 : la grille d'une offre, le score d'un CV adapté et celui du CV global.</summary>
    private static IServiceCollection AddCvScores(this IServiceCollection services)
    {
        services.AddScoped<IOfferGridRepository, EfOfferGridRepository>();
        services.AddScoped<ICommandHandler<SaveOfferGridCommand, SaveOfferGridResponse>, SaveOfferGridHandler>();
        services.AddScoped<OfferScorer>();

        services.AddScoped<ICvAssessmentRepository<TailoredCvScore>, EfTailoredCvScoreRepository>();
        services.AddScoped<CvAssessmentRequests<TailoredCvScore>>();
        services.AddScoped<ICommandHandler<RequestTailoredCvScoreCommand, RequestTailoredCvScoreResponse>, RequestTailoredCvScoreHandler>();
        services.AddScoped<ICommandHandler<SaveTailoredCvScoreCommand, SaveTailoredCvScoreResponse>, SaveTailoredCvScoreHandler>();
        services.AddScoped<IAiJobExecutor, TailoredCvScoreExecutor>();
        services.AddScoped<IMyTailoredCvScoreReader, SqlMyTailoredCvScoreReader>();
        services.AddScoped<IQueryHandler<GetMyTailoredCvScoreQuery, TailoredCvScoreReadModel>, GetMyTailoredCvScoreHandler>();

        services.AddScoped<ICvAssessmentRepository<CvQuality>, EfGlobalCvScoreRepository>();
        services.AddScoped<CvAssessmentRequests<CvQuality>>();
        services.AddScoped<ICommandHandler<RequestGlobalCvScoreCommand, RequestGlobalCvScoreResponse>, RequestGlobalCvScoreHandler>();
        services.AddScoped<ICommandHandler<SaveGlobalCvScoreCommand, SaveGlobalCvScoreResponse>, SaveGlobalCvScoreHandler>();
        services.AddScoped<IAiJobExecutor, GlobalCvScoreExecutor>();
        services.AddScoped<IMyGlobalCvScoreReader, SqlMyGlobalCvScoreReader>();
        services.AddScoped<IQueryHandler<GetMyGlobalCvScoreQuery, GlobalCvScoreReadModel>, GetMyGlobalCvScoreHandler>();
        return services;
    }

    /// <summary>UC-040 et UC-046 : la photo du CV et sa retouche.</summary>
    private static IServiceCollection AddCvPhoto(this IServiceCollection services)
    {
        services.AddScoped<ICvPhotoRepository, EfCvPhotoRepository>();
        services.AddSingleton<ICvPhotoImages, CvPhotoImages>();
        services.AddSingleton<ScriptedPhotoRetoucher>();
        services.AddSingleton<UnavailablePhotoRetoucher>();
        services.AddSingleton<IPhotoRetoucher>(SelectRetoucher);

        services.AddScoped<ICommandHandler<UploadCvPhotoCommand, UploadCvPhotoResponse>, UploadCvPhotoHandler>();
        services.AddScoped<ICommandHandler<SaveCvPhotoCommand, SaveCvPhotoResponse>, SaveCvPhotoHandler>();
        services.AddScoped<ICommandHandler<DeleteCvPhotoCommand, DeleteCvPhotoResponse>, DeleteCvPhotoHandler>();
        services.AddScoped<ICommandHandler<ChooseCvPhotoCommand, ChooseCvPhotoResponse>, ChooseCvPhotoHandler>();
        services.AddScoped<ICommandHandler<RequestPhotoRetouchCommand, RequestPhotoRetouchResponse>, RequestPhotoRetouchHandler>();
        services.AddScoped<ICommandHandler<SavePhotoRetouchCommand, SavePhotoRetouchResponse>, SavePhotoRetouchHandler>();
        services.AddScoped<IAiJobExecutor, PhotoRetouchExecutor>();

        services.AddScoped<ICvPhotoReader, SqlCvPhotoReader>();
        services.AddScoped<IQueryHandler<GetMyCvPhotoQuery, CvPhotoReadModel>, GetMyCvPhotoHandler>();
        services.AddScoped<IQueryHandler<GetMyCvPhotoImageQuery, CvPhotoImage>, GetMyCvPhotoImageHandler>();
        services.AddScoped<IQueryHandler<HasCvPhotoQuery, bool>, HasCvPhotoHandler>();
        services.AddScoped<IQueryHandler<HasGlobalCvQuery, bool>, HasGlobalCvHandler>();
        return services;
    }

    /// <summary>Gemini si une clé est configurée ; sinon l'assistant scripté (Development, Test) ; sinon <c>AI_UNAVAILABLE</c>.</summary>
    private static ICvAssistant SelectAssistant(IServiceProvider provider)
    {
        var gemini = provider.GetRequiredService<IOptions<GeminiOptions>>().Value;
        if (GeminiClient(gemini) is { } client)
        {
            return new ChatClientCvAssistant(client.AsIChatClient(gemini.Model), gemini.Model, provider.GetRequiredService<IAiCallLog>(), provider.GetRequiredService<IActivePrompts>(), provider.GetRequiredService<ILogger<ChatClientCvAssistant>>());
        }

        return provider.GetRequiredService<IOptions<AiJobOptions>>().Value.EnableScriptedAssistant
            ? new ReportedCvAssistant(provider.GetRequiredService<ScriptedCvAssistant>(), provider.GetRequiredService<IAiCallLog>(), provider.GetRequiredService<IActivePrompts>())
            : provider.GetRequiredService<UnavailableCvAssistant>();
    }

    /// <summary>UC-046 : même choix que l'assistant, avec le modèle d'images de Gemini.</summary>
    private static IPhotoRetoucher SelectRetoucher(IServiceProvider provider)
    {
        var gemini = provider.GetRequiredService<IOptions<GeminiOptions>>().Value;
        if (GeminiClient(gemini) is { } client)
        {
            return new GeminiPhotoRetoucher(client, gemini.ImageModel, provider.GetRequiredService<IAiCallLog>(), provider.GetRequiredService<IActivePrompts>(), provider.GetRequiredService<ILogger<GeminiPhotoRetoucher>>());
        }

        return provider.GetRequiredService<IOptions<AiJobOptions>>().Value.EnableScriptedAssistant
            ? new ReportedPhotoRetoucher(provider.GetRequiredService<ScriptedPhotoRetoucher>(), provider.GetRequiredService<IAiCallLog>(), provider.GetRequiredService<IActivePrompts>())
            : provider.GetRequiredService<UnavailablePhotoRetoucher>();
    }

    internal static Client? GeminiClient(GeminiOptions gemini) =>
        string.IsNullOrWhiteSpace(gemini.ApiKey)
            ? null
            : new Client(vertexAI: false, apiKey: gemini.ApiKey, httpOptions: new HttpOptions
            {
                Timeout = gemini.TimeoutSeconds * 1000,
                // UC-069 fait plusieurs appels de suite : un quota par minute atteint (429) ou une panne brève se réessaie.
                RetryOptions = new HttpRetryOptions { Attempts = 4, InitialDelay = 2, MaxDelay = 20 },
            });
}