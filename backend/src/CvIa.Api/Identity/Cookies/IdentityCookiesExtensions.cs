using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace CvIa.Api.Identity.Cookies;

internal static class IdentityCookiesExtensions
{
    public static IServiceCollection AddIdentityCookies(this IServiceCollection services)
    {
        services.AddOptions<IdentityCookiesOptions>()
            .BindConfiguration(IdentityCookiesOptions.SectionName)
            .ValidateOnStart();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<IdentityCookiesOptions>, IdentityCookiesOptionsValidator>());
        services.AddSingleton<DeviceCookie>();
        return services;
    }
}