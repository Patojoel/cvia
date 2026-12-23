using CvIa.Application.Documents.Commands.ForgetCvLayout;
using CvIa.Application.Documents.Commands.SaveCvLayout;
using CvIa.Application.Documents.Commands.SaveCvStyle;
using CvIa.Application.Documents.Ports;
using CvIa.Application.Documents.Queries.GetMyCoverLetterDocument;
using CvIa.Application.Documents.Queries.GetMyCvDocument;
using CvIa.Application.Documents.Queries.GetMyCvLayout;
using CvIa.Application.Documents.Queries.GetMyCvStyle;
using CvIa.Application.Documents.Subscribers;
using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.Documents;
using CvIa.Infrastructure.Documents.Persistence;
using CvIa.Infrastructure.Documents.Readers;
using CvIa.Infrastructure.Documents.Rendering;

using Microsoft.Extensions.DependencyInjection;

namespace CvIa.Infrastructure.Documents;

internal static class DocumentsServiceCollectionExtensions
{
    /// <summary>UC-041 à UC-045, UC-048 : modèle, format et apparence choisis, mise en page en PDF, Word ou aperçu.</summary>
    public static IServiceCollection AddDocumentsInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<ICvLayoutRepository, EfCvLayoutRepository>();
        services.AddScoped<ICvStyleRepository, EfCvStyleRepository>();
        services.AddSingleton<ICvRenderer, QuestPdfCvRenderer>();
        services.AddSingleton<ICoverLetterRenderer, CoverLetterRenderer>();
        services.AddScoped<ICommandHandler<SaveCvLayoutCommand, SaveCvLayoutResponse>, SaveCvLayoutHandler>();
        services.AddScoped<ICommandHandler<SaveCvStyleCommand, SaveCvStyleResponse>, SaveCvStyleHandler>();
        services.AddScoped<ICommandHandler<ForgetCvLayoutCommand, ForgetCvLayoutResponse>, ForgetCvLayoutHandler>();
        services.AddScoped<IIntegrationEventConsumer<GlobalCvDeleted>, WhenGlobalCvDeleted>();

        services.AddScoped<IDocumentCountryReader, SqlDocumentCountryReader>();
        services.AddScoped<ICvLayoutReader, EfCvLayoutReader>();
        services.AddScoped<ICvDocumentSourceReader, SqlCvDocumentSourceReader>();
        services.AddScoped<ICvStyleReader, SqlCvStyleReader>();
        services.AddScoped<IQueryHandler<GetMyCvStyleQuery, CvStyleReadModel>, GetMyCvStyleHandler>();
        services.AddScoped<IQueryHandler<GetMyCvLayoutQuery, CvLayoutReadModel>, GetMyCvLayoutHandler>();
        services.AddScoped<IQueryHandler<GetMyCvDocumentQuery, CvFileReadModel>, GetMyCvDocumentHandler>();
        services.AddScoped<IQueryHandler<GetMyCoverLetterDocumentQuery, CvFileReadModel>, GetMyCoverLetterDocumentHandler>();
        return services;
    }
}