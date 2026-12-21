namespace CvIa.Api.Shared.Csrf;

internal static class CsrfHeaderExtensions
{
    public static IApplicationBuilder UseCsrfHeader(this IApplicationBuilder app) =>
        app.UseMiddleware<CsrfHeaderMiddleware>();
}