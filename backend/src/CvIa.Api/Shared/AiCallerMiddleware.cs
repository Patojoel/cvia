using CvIa.Application.Ai;

namespace CvIa.Api.Shared;

/// <summary>
/// UC-082 : un appel au modèle fait pendant une requête (reformulation, transcription) est imputé au compte connecté. Les tâches de fond
/// posent leur compte elles-mêmes.
/// </summary>
internal static class AiCallerMiddleware
{
    public static IApplicationBuilder UseAiCaller(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            if (!Guid.TryParse(context.User.FindFirst("sub")?.Value, out var userId))
            {
                await next(context);
                return;
            }

            using var caller = context.RequestServices.GetRequiredService<AiCallContext>().For(userId);
            await next(context);
        });
}