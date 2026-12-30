using CvIa.Application.Ai.Ports;
using CvIa.Application.Portfolios.Commands.AddPortfolioImage;
using CvIa.Application.Portfolios.Commands.DeletePortfolio;
using CvIa.Application.Portfolios.Commands.DeletePortfolioImage;
using CvIa.Application.Portfolios.Commands.DeletePortfolioProject;
using CvIa.Application.Portfolios.Commands.PublishSite;
using CvIa.Application.Portfolios.Commands.RequestProjectDescription;
using CvIa.Application.Portfolios.Commands.SavePortfolio;
using CvIa.Application.Portfolios.Commands.SavePortfolioImage;
using CvIa.Application.Portfolios.Commands.SavePortfolioProject;
using CvIa.Application.Portfolios.Commands.SaveProjectDescription;
using CvIa.Application.Portfolios.Commands.UnpublishSite;
using CvIa.Application.Portfolios.Jobs;
using CvIa.Application.Portfolios.Ports;
using CvIa.Application.Portfolios.Queries.CheckSiteAddress;
using CvIa.Application.Portfolios.Queries.GetMyPortfolio;
using CvIa.Application.Portfolios.Queries.GetMyPortfolioImage;
using CvIa.Application.Portfolios.Queries.GetMyProjectDescription;
using CvIa.Application.Portfolios.Queries.GetPublicPortfolio;
using CvIa.Application.Portfolios.Queries.GetPublicPortfolioImage;
using CvIa.Application.Portfolios.Queries.GetPublicPortfolioPhoto;
using CvIa.Application.Portfolios.Subscribers;
using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.Portfolios;
using CvIa.Infrastructure.Portfolios.Persistence;
using CvIa.Infrastructure.Portfolios.Readers;

using Microsoft.Extensions.DependencyInjection;

namespace CvIa.Infrastructure.Portfolios;

internal static class PortfoliosServiceCollectionExtensions
{
    /// <summary>UC-101, UC-102, UC-109, UC-110 : le portfolio, son site et la description d'un projet par l'assistant.</summary>
    public static IServiceCollection AddPortfoliosInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<IPortfolioImages, PortfolioImages>();
        services.AddScoped<IPortfolioRepository, EfPortfolioRepository>();
        services.AddScoped<ICommandHandler<SavePortfolioCommand, SavePortfolioResponse>, SavePortfolioHandler>();
        services.AddScoped<ICommandHandler<SavePortfolioProjectCommand, SavePortfolioProjectResponse>, SavePortfolioProjectHandler>();
        services.AddScoped<ICommandHandler<DeletePortfolioProjectCommand, DeletePortfolioProjectResponse>, DeletePortfolioProjectHandler>();
        services.AddScoped<ICommandHandler<AddPortfolioImageCommand, AddPortfolioImageResponse>, AddPortfolioImageHandler>();
        services.AddScoped<ICommandHandler<SavePortfolioImageCommand, SavePortfolioImageResponse>, SavePortfolioImageHandler>();
        services.AddScoped<ICommandHandler<DeletePortfolioImageCommand, DeletePortfolioImageResponse>, DeletePortfolioImageHandler>();
        services.AddScoped<ICommandHandler<DeletePortfolioCommand, DeletePortfolioResponse>, DeletePortfolioHandler>();
        services.AddScoped<IMyPortfolioReader, SqlMyPortfolioReader>();
        services.AddScoped<IMyPortfolioImageReader, EfMyPortfolioImageReader>();
        services.AddScoped<IQueryHandler<GetMyPortfolioQuery, PortfolioReadModel>, GetMyPortfolioHandler>();
        services.AddScoped<IQueryHandler<GetMyPortfolioImageQuery, PortfolioImageReadModel>, GetMyPortfolioImageHandler>();

        services.AddScoped<IPortfolioSiteRepository, EfPortfolioSiteRepository>();
        services.AddScoped<ICommandHandler<PublishSiteCommand, PublishSiteResponse>, PublishSiteHandler>();
        services.AddScoped<ICommandHandler<UnpublishSiteCommand, UnpublishSiteResponse>, UnpublishSiteHandler>();
        services.AddScoped<IIntegrationEventConsumer<GlobalCvDeleted>, WhenGlobalCvDeleted>();
        services.AddScoped<ISiteAddressReader, EfSiteAddressReader>();
        services.AddScoped<IQueryHandler<CheckSiteAddressQuery, SiteAddressReadModel>, CheckSiteAddressHandler>();
        services.AddScoped<IPublicSiteReader, SqlPublicSiteReader>();
        services.AddScoped<IQueryHandler<GetPublicPortfolioQuery, PublicPortfolioReadModel>, GetPublicPortfolioHandler>();
        services.AddScoped<IQueryHandler<GetPublicPortfolioPhotoQuery, PublicPortfolioPhoto>, GetPublicPortfolioPhotoHandler>();
        services.AddScoped<IQueryHandler<GetPublicPortfolioImageQuery, PublicPortfolioImage>, GetPublicPortfolioImageHandler>();

        services.AddScoped<IProjectDescriptionRepository, EfProjectDescriptionRepository>();
        services.AddScoped<ICommandHandler<RequestProjectDescriptionCommand, RequestProjectDescriptionResponse>, RequestProjectDescriptionHandler>();
        services.AddScoped<ICommandHandler<SaveProjectDescriptionCommand, SaveProjectDescriptionResponse>, SaveProjectDescriptionHandler>();
        services.AddScoped<IAiJobExecutor, ProjectDescriptionExecutor>();
        services.AddScoped<IMyProjectDescriptionReader, SqlMyProjectDescriptionReader>();
        services.AddScoped<IQueryHandler<GetMyProjectDescriptionQuery, ProjectDescriptionReadModel>, GetMyProjectDescriptionHandler>();
        return services;
    }
}