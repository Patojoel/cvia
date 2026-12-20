using Serilog;
using Serilog.Formatting.Compact;

namespace CvIa.Api.Shared.Logging;

internal static class LoggingExtensions
{
    /// <summary>Logs Serilog en JSON sur la sortie standard, données personnelles masquées.</summary>
    public static IServiceCollection AddStructuredLogging(this IServiceCollection services, IConfiguration configuration) =>
        services.AddSerilog(logger => logger
            .ReadFrom.Configuration(configuration)
            .Enrich.FromLogContext()
            .Enrich.With<PersonalDataMaskingEnricher>()
            .WriteTo.Console(new PersonalDataMaskingFormatter(new RenderedCompactJsonFormatter())));
}