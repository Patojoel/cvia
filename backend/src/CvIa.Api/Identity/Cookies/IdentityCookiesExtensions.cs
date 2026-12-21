using Microsoft.Extensions.Options;

namespace CvIa.Api.Identity.Cookies;

internal static class IdentityCookiesExtensions
{
    public static IServiceCollection AddIdentityCookies(this IServiceCollection services, IHostEnvironment environment)
    {
        services.AddOptions<IdentityCookiesOptions>()
            .BindConfiguration(IdentityCookiesOptions.SectionName)
            .Validate(cookies => cookies.Secure || !environment.IsProduction(), "Identity:Cookies:Secure = false est refusé en Production.")
            .ValidateOnStart();
        services.AddSingleton<DeviceCookie>();
        return services;
    }
}