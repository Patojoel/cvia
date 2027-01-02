using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;

using CvIa.Api.Identity.Cookies;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace CvIa.Api.Shared.RateLimiting;

internal static class RateLimitingExtensions
{
    private const int SegmentsPerWindow = 6;

    private static readonly TimeSpan Day = TimeSpan.FromHours(24);

    /// <summary>Un envoi en cours se termine vite : l'image refusée peut repartir après ce délai.</summary>
    private static readonly TimeSpan UploadRetryDelay = TimeSpan.FromSeconds(5);

    /// <summary>Politiques <c>otp-ip</c>, <c>auth-ip</c> et <c>session</c> (fenêtre glissante par IP, ou par jeton de renouvellement) ; un refus répond 429 en ProblemDetails.</summary>
    public static IServiceCollection AddRateLimiting(this IServiceCollection services)
    {
        services.AddOptions<RateLimitingOptions>()
            .BindConfiguration(RateLimitingOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddRateLimiter(_ => { });
        services.AddOptions<RateLimiterOptions>().Configure<IOptions<RateLimitingOptions>>((limiter, settings) =>
        {
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            // Cette politique ne fait que marquer les routes de code : leurs deux limites sont chaînées dans le limiteur global.
            limiter.AddPolicy(RateLimitPolicies.OtpPerIp, _ => RateLimitPartition.GetNoLimiter("otp"));
            limiter.AddPolicy(RateLimitPolicies.AuthPerIp, context =>
                SlidingPerIp(context, settings.Value.AuthRequestsPerIpPerMinute, TimeSpan.FromMinutes(1)));
            limiter.AddPolicy(RateLimitPolicies.EmailPerUser, context => PerUser(context, settings.Value.EmailConfirmationsPerUserPerHour, TimeSpan.FromHours(1)));
            limiter.AddPolicy(RateLimitPolicies.PaymentsPerUser, context => PerUser(context, settings.Value.PaymentsPerUserPerHour, TimeSpan.FromHours(1)));
            limiter.AddPolicy(RateLimitPolicies.AiJobsPerUser, context => PerUser(context, settings.Value.AiJobsPerUserPerHour, TimeSpan.FromHours(1)));
            limiter.AddPolicy(RateLimitPolicies.JobOffersPerUser, context => PerUser(context, settings.Value.JobOffersPerUserPerHour, TimeSpan.FromHours(1)));
            limiter.AddPolicy(RateLimitPolicies.JobSearchesPerUser, context => PerUser(context, settings.Value.JobSearchesPerUserPerHour, TimeSpan.FromHours(1)));
            limiter.AddPolicy(RateLimitPolicies.JobSearchCountsPerUser, context => PerUser(context, settings.Value.JobSearchCountsPerUserPerHour, TimeSpan.FromHours(1)));
            limiter.AddPolicy(RateLimitPolicies.JobSearchReadsPerUser, context => PerUser(context, settings.Value.JobSearchReadsPerUserPerMinute, TimeSpan.FromMinutes(1)));
            limiter.AddPolicy(RateLimitPolicies.OfferComparisonsPerUser, context => PerUser(context, settings.Value.OfferComparisonsPerUserPerHour, TimeSpan.FromHours(1)));
            limiter.AddPolicy(RateLimitPolicies.CvScoresPerUser, context => PerUser(context, settings.Value.CvScoresPerUserPerHour, TimeSpan.FromHours(1)));
            limiter.AddPolicy(RateLimitPolicies.AssistantPerUser, context => PerUser(context, settings.Value.AssistantRequestsPerUserPerHour, TimeSpan.FromHours(1)));
            limiter.AddPolicy(RateLimitPolicies.JobChoicesPerUser, context => PerUser(context, settings.Value.JobChoicesPerUserPerHour, TimeSpan.FromHours(1)));
            limiter.AddPolicy(RateLimitPolicies.DocumentsPerUser, context => PerUser(context, settings.Value.DocumentRequestsPerUserPerHour, TimeSpan.FromHours(1)));
            limiter.AddPolicy(RateLimitPolicies.CvEditsPerUser, context => PerUser(context, settings.Value.CvEditsPerUserPerHour, TimeSpan.FromHours(1)));
            limiter.AddPolicy(RateLimitPolicies.MyImagesPerUser, context => PerUser(context, settings.Value.MyImagesPerUserPerMinute, TimeSpan.FromMinutes(1)));
            limiter.AddPolicy(RateLimitPolicies.MyOffersPerUser, context => PerUser(context, settings.Value.MyOffersPerUserPerMinute, TimeSpan.FromMinutes(1)));
            limiter.AddPolicy(RateLimitPolicies.MyHistoriesPerUser, context => PerUser(context, settings.Value.MyHistoriesPerUserPerMinute, TimeSpan.FromMinutes(1)));
            limiter.AddPolicy(RateLimitPolicies.ApplicationsPerUser, context => PerUser(context, settings.Value.ApplicationsPerUserPerHour, TimeSpan.FromHours(1)));
            limiter.AddPolicy(RateLimitPolicies.DataExportsPerUser, context => PerUser(context, settings.Value.DataExportsPerUserPerHour, TimeSpan.FromHours(1)));
            limiter.AddPolicy(RateLimitPolicies.SiteAddressesPerUser, context => PerUser(context, settings.Value.SiteAddressChecksPerUserPerHour, TimeSpan.FromHours(1)));
            limiter.AddPolicy(RateLimitPolicies.AdminPerUser, context => PerUser(context, settings.Value.AdminRequestsPerUserPerMinute, TimeSpan.FromMinutes(1)));
            limiter.AddPolicy(RateLimitPolicies.WebhooksPerIp, context =>
                SlidingPerIp(context, settings.Value.PaymentWebhooksPerIpPerMinute, TimeSpan.FromMinutes(1)));
            limiter.AddPolicy(RateLimitPolicies.PublicPagesPerIp, context =>
                SlidingPerIp(context, settings.Value.PublicPagesPerIpPerMinute, TimeSpan.FromMinutes(1)));
            limiter.AddPolicy(RateLimitPolicies.PublicImagesPerIp, context =>
                SlidingPerIp(context, settings.Value.PublicImagesPerIpPerMinute, TimeSpan.FromMinutes(1)));
            limiter.AddPolicy(RateLimitPolicies.PublicFilesPerIp, context =>
                SlidingPerIp(context, settings.Value.PublicFilesPerIpPerHour, TimeSpan.FromHours(1)));
            limiter.AddPolicy(RateLimitPolicies.Session, context => PerRefreshToken(context, settings.Value.SessionRequestsPerTokenPerMinute));
            // Le filet par IP de la politique « session » : un cookie qui change à chaque appel ne contourne pas le compteur par jeton.
            var codesPerDay = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                IsCodeRequestRoute(context)
                    ? SlidingPerIp(context, settings.Value.OtpRequestsPerIpPerDay, Day)
                    : RateLimitPartition.GetNoLimiter("none"));
            var others = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                IsSessionRoute(context)
                    ? SlidingPerIp(context, settings.Value.SessionRequestsPerIpPerMinute, TimeSpan.FromMinutes(1))
                    : IsAdminSearch(context)
                        ? PerUser(context, settings.Value.AdminSearchesPerUserPerMinute, TimeSpan.FromMinutes(1))
                        : IsCodeRequestRoute(context)
                            // Le préfixe sépare ce compteur du filet par adresse des sessions, dans ce même limiteur.
                            ? SlidingPerIp(context, settings.Value.OtpRequestsPerIpPerHour, TimeSpan.FromHours(1), "otp:")
                            : RateLimitPartition.GetNoLimiter("none"));
            var uploadsAtOnce = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                IsImageUpload(context) ? AtOncePerUser(context, settings.Value.ImageUploadsAtOncePerUser) : RateLimitPartition.GetNoLimiter("none"));
            // Un import lit un classeur entier en mémoire : un seul à la fois par compte.
            var importsAtOnce = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                IsSourceImport(context) ? AtOncePerUser(context, 1) : RateLimitPartition.GetNoLimiter("none"));
            // L'heure avant le jour : un appel qu'elle refuse ne consomme pas la journée d'une adresse que des abonnés partagent.
            limiter.GlobalLimiter = PartitionedRateLimiter.CreateChained(others, codesPerDay, uploadsAtOnce, importsAtOnce);
            limiter.OnRejected = (rejected, cancellationToken) => WriteRejection(rejected, codesPerDay, cancellationToken);
        });

        return services;
    }

    // Sans cookie, l'appel n'a pas de compteur propre : le filet par IP le borne, et auth-ip reste intact.
    private static RateLimitPartition<string> PerRefreshToken(HttpContext context, int permits)
    {
        var token = SessionCookies.ReadRefreshToken(context.Request);
        return token is null
            ? RateLimitPartition.GetNoLimiter("no-token")
            : RateLimitPartition.GetSlidingWindowLimiter(
                "rt:" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))),
                _ => Window(permits, TimeSpan.FromMinutes(1)));
    }

    // Un compte, une fenêtre : la route est authentifiée, donc `sub` existe ; sans lui, le 401 répond avant tout envoi.
    private static RateLimitPartition<string> PerUser(HttpContext context, int permits, TimeSpan window)
    {
        var sub = context.User.FindFirst("sub")?.Value;
        return sub is null
            ? RateLimitPartition.GetNoLimiter("anonymous")
            : RateLimitPartition.GetSlidingWindowLimiter("user:" + sub, _ => Window(permits, window));
    }

    // Le nombre d'appels en cours, pas une fenêtre : la place se rend dès que la réponse est partie.
    private static RateLimitPartition<string> AtOncePerUser(HttpContext context, int permits)
    {
        var sub = context.User.FindFirst("sub")?.Value;
        return sub is null
            ? RateLimitPartition.GetNoLimiter("anonymous")
            : RateLimitPartition.GetConcurrencyLimiter("user:" + sub, _ => new ConcurrencyLimiterOptions { PermitLimit = permits, QueueLimit = 0 });
    }

    private static bool IsCodeRequestRoute(HttpContext context) =>
        context.GetEndpoint()?.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName == RateLimitPolicies.OtpPerIp;

    private static bool IsSessionRoute(HttpContext context) =>
        context.GetEndpoint()?.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName == RateLimitPolicies.Session;

    private static bool IsAdminSearch(HttpContext context) =>
        context.GetEndpoint()?.Metadata.GetMetadata<AdminSearchRoute>() is not null;

    private static bool IsImageUpload(HttpContext context) =>
        context.GetEndpoint()?.Metadata.GetMetadata<ImageUploadRoute>() is not null;

    private static bool IsSourceImport(HttpContext context) =>
        context.GetEndpoint()?.Metadata.GetMetadata<SourceImportRoute>() is not null;

    private static RateLimitPartition<string> SlidingPerIp(HttpContext context, int permits, TimeSpan window, string prefix = "") =>
        RateLimitPartition.GetSlidingWindowLimiter(prefix + ClientKey(context.Connection.RemoteIpAddress), _ => Window(permits, window));

    private static SlidingWindowRateLimiterOptions Window(int permits, TimeSpan window) =>
        new()
        {
            PermitLimit = permits,
            Window = window,
            SegmentsPerWindow = SegmentsPerWindow,
            QueueLimit = 0,
        };

    // Un foyer ou un opérateur reçoit un /64 entier en IPv6 : compter chaque adresse laisserait l'attaquant changer de compteur à volonté.
    private static string ClientKey(IPAddress? address)
    {
        if (address is null)
        {
            return "unknown";
        }

        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        return address.AddressFamily == AddressFamily.InterNetworkV6
            ? "v6:" + Convert.ToHexString(address.GetAddressBytes().AsSpan(0, 8))
            : address.ToString();
    }

    // Une fenêtre glissante ne donne pas son délai : on annonce la fenêtre entière, la borne haute sûre.
    private static TimeSpan WindowOf(HttpContext context) =>
        context.GetEndpoint()?.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName is RateLimitPolicies.OtpPerIp or RateLimitPolicies.EmailPerUser or RateLimitPolicies.PaymentsPerUser
                or RateLimitPolicies.AiJobsPerUser or RateLimitPolicies.JobOffersPerUser or RateLimitPolicies.AssistantPerUser or RateLimitPolicies.DocumentsPerUser
                or RateLimitPolicies.CvEditsPerUser or RateLimitPolicies.ApplicationsPerUser or RateLimitPolicies.OfferComparisonsPerUser or RateLimitPolicies.CvScoresPerUser or RateLimitPolicies.JobChoicesPerUser or RateLimitPolicies.JobSearchesPerUser or RateLimitPolicies.JobSearchCountsPerUser or RateLimitPolicies.PublicFilesPerIp or RateLimitPolicies.DataExportsPerUser or RateLimitPolicies.SiteAddressesPerUser
            ? TimeSpan.FromHours(1)
            : TimeSpan.FromMinutes(1);

    private static async ValueTask WriteRejection(
        OnRejectedContext rejected, PartitionedRateLimiter<HttpContext> codesPerDay, CancellationToken cancellationToken)
    {
        var context = rejected.HttpContext;
        // Journée épuisée : attendre une heure ne servirait à rien. La fenêtre glissante ne donne pas son délai, on annonce la borne haute.
        var dayUsedUp = IsCodeRequestRoute(context) && codesPerDay.GetStatistics(context)?.CurrentAvailablePermits == 0;
        var retryAfter = dayUsedUp ? Day
            : rejected.Lease.TryGetMetadata(MetadataName.RetryAfter, out var delay) ? delay
            // Seul le limiteur d'appels en cours donne une raison ; une fenêtre n'en donne pas.
            : rejected.Lease.TryGetMetadata(MetadataName.ReasonPhrase, out _) ? UploadRetryDelay
            : WindowOf(context);
        var retryAfterSeconds = (int)Math.Ceiling(retryAfter.TotalSeconds);
        context.Response.Headers.RetryAfter = retryAfterSeconds.ToString(CultureInfo.InvariantCulture);

        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status429TooManyRequests,
            Detail = "Trop de requêtes. Réessaie plus tard.",
        };
        problem.Extensions["code"] = "TOO_MANY_REQUESTS";
        problem.Extensions["retryAfterSeconds"] = retryAfterSeconds;
        await context.RequestServices.GetRequiredService<IProblemDetailsService>().TryWriteAsync(
            new ProblemDetailsContext { HttpContext = context, ProblemDetails = problem });
    }
}