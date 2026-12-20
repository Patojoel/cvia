namespace CvIa.Api.Shared;

internal static class CorsExtensions
{
    /// <summary>CORS en liste blanche, lue dans <c>Cors:AllowedOrigins</c>. Une liste vide n'autorise aucune origine.</summary>
    public static IServiceCollection AddCorsAllowList(this IServiceCollection services, IConfiguration configuration, bool isProduction)
    {
        var origins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
        ValidateOrigins(origins, isProduction);

        return services.AddCors(options => options.AddDefaultPolicy(policy => policy
            .WithOrigins(origins)
            .AllowAnyHeader()
            .AllowAnyMethod()));
    }

    internal static void ValidateOrigins(string[] origins, bool isProduction)
    {
        if (origins.Contains("*"))
        {
            throw new InvalidOperationException("Cors:AllowedOrigins ne peut pas contenir '*' : liste les origines une à une.");
        }

        if (!isProduction)
        {
            return;
        }

        if (origins.Length == 0)
        {
            throw new InvalidOperationException("Cors:AllowedOrigins est vide : en production, liste les origines autorisées.");
        }

        if (origins.Any(origin => !origin.StartsWith("https://", StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException("Cors:AllowedOrigins : en production, chaque origine doit commencer par https://.");
        }
    }
}