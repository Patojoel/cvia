using CvIa.Application.Admin.Commands.RecordAdminAction;
using CvIa.Application.Admin.Subscribers;
using CvIa.Application.Shared;
using CvIa.Domain.Admin;
using CvIa.Domain.Shared;
using CvIa.Infrastructure.Admin.Persistence;

using Microsoft.Extensions.DependencyInjection;

namespace CvIa.Infrastructure.Admin;

internal static class AdminServiceCollectionExtensions
{
    public static IServiceCollection AddAdminInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IAdminAuditRepository, EfAdminAuditRepository>();
        services.AddScoped<ICommandHandler<RecordAdminActionCommand, RecordAdminActionResponse>, RecordAdminActionHandler>();
        services.AddScoped<IDomainEventSubscriber<IAdministrativeAction>, WhenAdministrativeActionTaken>();
        return services;
    }
}