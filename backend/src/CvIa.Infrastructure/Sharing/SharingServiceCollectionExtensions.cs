using CvIa.Application.Cv.Queries.GetMyCvPhoto;
using CvIa.Application.Documents.Queries.GetMyCvDocument;
using CvIa.Application.Shared;
using CvIa.Application.Sharing.Commands.CloseCvLinks;
using CvIa.Application.Sharing.Commands.ClosePublicLink;
using CvIa.Application.Sharing.Commands.SavePublicLink;
using CvIa.Application.Sharing.Ports;
using CvIa.Application.Sharing.Queries;
using CvIa.Application.Sharing.Queries.GetPublicFile;
using CvIa.Application.Sharing.Queries.GetPublicPage;
using CvIa.Application.Sharing.Queries.GetPublicPhoto;
using CvIa.Application.Sharing.Queries.ListMyPublicLinks;
using CvIa.Application.Sharing.Subscribers;
using CvIa.Domain.Cv;
using CvIa.Domain.Sharing;
using CvIa.Infrastructure.Sharing.Persistence;
using CvIa.Infrastructure.Sharing.Readers;

using Microsoft.Extensions.DependencyInjection;

namespace CvIa.Infrastructure.Sharing;

internal static class SharingServiceCollectionExtensions
{
    /// <summary>UC-100 : la page publique d'un CV.</summary>
    public static IServiceCollection AddSharingInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<IPublicTokens, PublicTokens>();
        services.AddScoped<IPublicLinkRepository, EfPublicLinkRepository>();
        services.AddScoped<ICommandHandler<SavePublicLinkCommand, SavePublicLinkResponse>, SavePublicLinkHandler>();
        services.AddScoped<ICommandHandler<ClosePublicLinkCommand, ClosePublicLinkResponse>, ClosePublicLinkHandler>();
        services.AddScoped<ICommandHandler<CloseCvLinksCommand, CloseCvLinksResponse>, CloseCvLinksHandler>();
        services.AddScoped<IIntegrationEventConsumer<GlobalCvDeleted>, WhenGlobalCvDeleted>();

        services.AddScoped<IMyPublicLinksReader, SqlMyPublicLinksReader>();
        services.AddScoped<IPublicPageReader, EfPublicPageReader>();
        services.AddScoped<IQueryHandler<ListMyPublicLinksQuery, IReadOnlyList<PublicLinkReadModel>>, ListMyPublicLinksHandler>();
        services.AddScoped<IQueryHandler<GetPublicPageQuery, PublicPageReadModel>, GetPublicPageHandler>();
        services.AddScoped<IQueryHandler<GetPublicPhotoQuery, CvPhotoImage>, GetPublicPhotoHandler>();
        services.AddScoped<IQueryHandler<GetPublicFileQuery, CvFileReadModel>, GetPublicFileHandler>();
        return services;
    }
}