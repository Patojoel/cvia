using CvIa.Application.DataExport.Queries.ExportMyData;
using CvIa.Application.Shared;

using Microsoft.Extensions.DependencyInjection;

namespace CvIa.Infrastructure.DataExport;

internal static class DataExportServiceCollectionExtensions
{
    /// <summary>UC-107 : télécharger ses données.</summary>
    public static IServiceCollection AddDataExportInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<DataExportLimit>();
        services.AddScoped<IMyDataArchive, SqlMyDataArchive>();
        services.AddScoped<IQueryHandler<ExportMyDataQuery, MyDataFile>, ExportMyDataHandler>();
        return services;
    }
}