using CvIa.Application.Ai.Commands.CompleteAiJob;
using CvIa.Application.Ai.Commands.FailAiJob;
using CvIa.Application.Ai.Commands.RequestAiJob;
using CvIa.Application.Ai.Ports;
using CvIa.Application.Ai.Queries.GetMyAiJob;
using CvIa.Application.Cv.Commands.ChooseCvPhoto;
using CvIa.Application.Cv.Commands.CompleteCvDraft;
using CvIa.Application.Cv.Commands.ConfirmCvImport;
using CvIa.Application.Cv.Commands.CreateGlobalCvFromDraft;
using CvIa.Application.Cv.Commands.DeleteCvPhoto;
using CvIa.Application.Cv.Commands.DeleteGlobalCv;
using CvIa.Application.Cv.Commands.EditGlobalCv;
using CvIa.Application.Cv.Commands.RequestCvImprovement;
using CvIa.Application.Cv.Commands.RequestPhotoRetouch;
using CvIa.Application.Cv.Commands.RewriteText;
using CvIa.Application.Cv.Commands.SaveCvDraft;
using CvIa.Application.Cv.Commands.SaveCvImport;
using CvIa.Application.Cv.Commands.SaveCvImprovement;
using CvIa.Application.Cv.Commands.SavePhotoRetouch;
using CvIa.Application.Cv.Commands.StartCvImport;
using CvIa.Application.Cv.Commands.TranscribeAudio;
using CvIa.Application.Cv.Commands.UploadCvPhoto;
using CvIa.Application.Cv.Jobs;
using CvIa.Application.Cv.Ports;
using CvIa.Application.Cv.Queries.GetMyCvDraft;
using CvIa.Application.Cv.Queries.GetMyCvImport;
using CvIa.Application.Cv.Queries.GetMyCvImprovement;
using CvIa.Application.Cv.Queries.GetMyCvPhoto;
using CvIa.Application.Cv.Queries.GetMyCvPhotoImage;
using CvIa.Application.Cv.Queries.GetMyGlobalCv;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Cv;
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
        services.AddScoped<IAiJobRepository, EfAiJobRepository>();
        services.AddScoped<ICommandHandler<RequestAiJobCommand, RequestAiJobResponse>, RequestAiJobHandler>();
        services.AddScoped<ICommandHandler<CompleteAiJobCommand, CompleteAiJobResponse>, CompleteAiJobHandler>();
        services.AddScoped<ICommandHandler<FailAiJobCommand, FailAiJobResponse>, FailAiJobHandler>();
        services.AddScoped<IMyAiJobReader, SqlMyAiJobReader>();
        services.AddScoped<IQueryHandler<GetMyAiJobQuery, AiJobReadModel>, GetMyAiJobHandler>();
        services.AddSingleton<AiJobRunner>();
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
        return services.AddCvPhoto();
    }

    /// <summary>UC-040 et UC-046 : la photo du CV et sa retouche.</summary>
    private static IServiceCollection AddCvPhoto(this IServiceCollection services)
    {
        services.AddScoped<ICvPhotoRepository, EfCvPhotoRepository>();
        services.AddSingleton<ScriptedPhotoRetoucher>();
        services.AddSingleton<UnavailablePhotoRetoucher>();
        services.AddSingleton<IPhotoRetoucher>(SelectRetoucher);

        services.AddScoped<ICommandHandler<UploadCvPhotoCommand, UploadCvPhotoResponse>, UploadCvPhotoHandler>();
        services.AddScoped<ICommandHandler<DeleteCvPhotoCommand, DeleteCvPhotoResponse>, DeleteCvPhotoHandler>();
        services.AddScoped<ICommandHandler<ChooseCvPhotoCommand, ChooseCvPhotoResponse>, ChooseCvPhotoHandler>();
        services.AddScoped<ICommandHandler<RequestPhotoRetouchCommand, RequestPhotoRetouchResponse>, RequestPhotoRetouchHandler>();
        services.AddScoped<ICommandHandler<SavePhotoRetouchCommand, SavePhotoRetouchResponse>, SavePhotoRetouchHandler>();
        services.AddScoped<IAiJobExecutor, PhotoRetouchExecutor>();

        services.AddScoped<ICvPhotoReader, SqlCvPhotoReader>();
        services.AddScoped<IQueryHandler<GetMyCvPhotoQuery, CvPhotoReadModel>, GetMyCvPhotoHandler>();
        services.AddScoped<IQueryHandler<GetMyCvPhotoImageQuery, CvPhotoImage>, GetMyCvPhotoImageHandler>();
        return services;
    }

    /// <summary>Gemini si une clé est configurée ; sinon l'assistant scripté (Development, Test) ; sinon <c>AI_UNAVAILABLE</c>.</summary>
    private static ICvAssistant SelectAssistant(IServiceProvider provider)
    {
        var gemini = provider.GetRequiredService<IOptions<GeminiOptions>>().Value;
        if (GeminiClient(gemini) is { } client)
        {
            return new ChatClientCvAssistant(client.AsIChatClient(gemini.Model), provider.GetRequiredService<ILogger<ChatClientCvAssistant>>());
        }

        return provider.GetRequiredService<IOptions<AiJobOptions>>().Value.EnableScriptedAssistant
            ? provider.GetRequiredService<ScriptedCvAssistant>()
            : provider.GetRequiredService<UnavailableCvAssistant>();
    }

    /// <summary>UC-046 : même choix que l'assistant, avec le modèle d'images de Gemini.</summary>
    private static IPhotoRetoucher SelectRetoucher(IServiceProvider provider)
    {
        var gemini = provider.GetRequiredService<IOptions<GeminiOptions>>().Value;
        if (GeminiClient(gemini) is { } client)
        {
            return new GeminiPhotoRetoucher(client, gemini.ImageModel, provider.GetRequiredService<ILogger<GeminiPhotoRetoucher>>());
        }

        return provider.GetRequiredService<IOptions<AiJobOptions>>().Value.EnableScriptedAssistant
            ? provider.GetRequiredService<ScriptedPhotoRetoucher>()
            : provider.GetRequiredService<UnavailablePhotoRetoucher>();
    }

    private static Client? GeminiClient(GeminiOptions gemini) =>
        string.IsNullOrWhiteSpace(gemini.ApiKey)
            ? null
            : new Client(vertexAI: false, apiKey: gemini.ApiKey, httpOptions: new HttpOptions { Timeout = gemini.TimeoutSeconds * 1000 });
}