using Microsoft.Extensions.Options;

namespace CvIa.Api.Identity.Google;

internal static class GoogleServiceCollectionExtensions
{
    public static IServiceCollection AddGoogleSignIn(this IServiceCollection services, IHostEnvironment environment)
    {
        services.AddOptions<FrontendOptions>()
            .BindConfiguration(FrontendOptions.SectionName)
            .ValidateDataAnnotations()
            .Validate(
                frontend => Uri.TryCreate(frontend.BaseUrl, UriKind.Absolute, out var url) && url.Scheme is "http" or "https",
                "Frontend:BaseUrl doit être une adresse absolue http(s).")
            .Validate(
                frontend => !environment.IsProduction() || frontend.BaseUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase),
                "Frontend:BaseUrl doit commencer par https:// en Production.")
            .ValidateOnStart();
        services.AddScoped<GoogleSignInCookie>();
        services.AddScoped<GoogleSignInFlow>();
        return services;
    }
}