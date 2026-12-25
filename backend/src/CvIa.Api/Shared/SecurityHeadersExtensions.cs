namespace CvIa.Api.Shared;

internal static class SecurityHeadersExtensions
{
    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app) =>
        app.Use((context, next) =>
        {
            // Posés au départ de la réponse : le gestionnaire d'exceptions vide les en-têtes avant d'écrire la sienne.
            context.Response.OnStarting(static state =>
            {
                var response = ((HttpContext)state).Response;
                var headers = response.Headers;
                headers.XContentTypeOptions = "nosniff";
                headers.XFrameOptions = "DENY";
                headers["Referrer-Policy"] = "no-referrer";
                headers.CacheControl =
                    response.StatusCode == StatusCodes.Status200OK
                    && response.HttpContext.GetEndpoint()?.Metadata.GetMetadata<BrowserCacheable>() is not null
                        ? "private, max-age=86400, immutable"
                        : "no-store";
                headers.ContentSecurityPolicy = "default-src 'none'; frame-ancestors 'none'";
                return Task.CompletedTask;
            }, context);
            return next(context);
        });
}