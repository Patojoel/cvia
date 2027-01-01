using System.Globalization;
using System.IO.Compression;
using System.Resources;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

using CvIa.Application.DataExport.Queries.ExportMyData;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.DataExport;

/// <summary>
/// UC-107 : un tableau JSON par table du compte, lu par une seule requête (donc à un seul instant), et les images en fichiers. L'archive
/// s'écrit au fil de l'eau dans un fichier temporaire : ni elle, ni les images ne tiennent ensemble en mémoire. Une table ou une colonne
/// ajoutée plus tard doit être exportée ou écartée exprès : deux tests le vérifient.
/// </summary>
internal sealed class SqlMyDataArchive(CvIaDbContext db, DataExportLimit limit, TimeProvider clock) : IMyDataArchive
{
    /// <summary>Les tables du compte qui ne sont pas dans le JSON, et pourquoi.</summary>
    internal static readonly IReadOnlyDictionary<string, string> NotInTheJson = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["session_refresh_tokens"] = "secret : l'empreinte d'un jeton de session",
        ["user_email_confirmations"] = "secret : l'empreinte d'un lien de confirmation",
        ["payer_requests"] = "empreinte du numéro payeur, qui peut être celui de quelqu'un d'autre, effacée au bout d'une heure environ",
        ["ai_job_inputs"] = "copie temporaire d'un fichier envoyé, effacée après la tâche",
        ["cv_photos"] = "fichier à part, dans photos/",
        ["cv_photo_retouches"] = "fichier à part, dans photos/",
        ["portfolio_images"] = "fichiers à part, dans portfolio/",
    };

    /// <summary>Colonnes retirées : l'id du compte (répété partout), les secrets, ce qui désigne un autre compte
    /// (un admin, un parrain et son code, ou le filleul dans <c>source_id</c>) et la technique.</summary>
    internal static readonly string[] Hidden =
        ["user_id", "admin_id", "referrer_id", "referral_code", "source_id", "endpoint", "token", "token_hash", "url_hash", "sheet_hash", "source_hash", "fingerprint", "query_hash", "idempotency_key", "schema_version", "version"];

    private static readonly JsonWriterOptions Readable = new() { Indented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private static readonly ResourceManager Texts = new("CvIa.Infrastructure.DataExport.Resources.DataExport", typeof(SqlMyDataArchive).Assembly);

    public Task<MyDataFile> Of(Guid userId, string language, CancellationToken cancellationToken) =>
        limit.Run(() => Write(userId, language, cancellationToken), cancellationToken);

    private async Task<MyDataFile> Write(Guid userId, string language, CancellationToken cancellationToken)
    {
        var culture = CultureInfo.GetCultureInfo(language == "en" ? "en" : "fr");
        string Text(string key) => Texts.GetString(key, culture)!;

        var file = TemporaryFile();
        try
        {
            await using (var archive = new ZipArchive(file, ZipArchiveMode.Create, leaveOpen: true))
            {
                await Add(archive, Text("ReadmeName"), Encoding.UTF8.GetBytes(Readme(Text)), cancellationToken);
                await AddSections(archive, Text("DataName"), userId, cancellationToken);
                await AddImages(archive, userId, cancellationToken);
            }

            file.Position = 0;
            return new MyDataFile(file, Text("ArchiveName"));
        }
        catch
        {
            await file.DisposeAsync();
            throw;
        }
    }

    /// <summary>Lisible par le service seul, et effacé dès qu'il se ferme.</summary>
    private static FileStream TemporaryFile()
    {
        var options = new FileStreamOptions
        {
            Mode = FileMode.CreateNew,
            Access = FileAccess.ReadWrite,
            Share = FileShare.None,
            Options = FileOptions.Asynchronous | FileOptions.DeleteOnClose,
        };
        if (!OperatingSystem.IsWindows())
        {
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        }

        return new FileStream(Path.Combine(Path.GetTempPath(), $"cvia-export-{Guid.NewGuid():N}.zip"), options);
    }

    private string Readme(Func<string, string> text) =>
        string.Format(CultureInfo.InvariantCulture, text("Readme"), clock.GetUtcNow().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Replace("\r\n", "\n", StringComparison.Ordinal);

    private async Task AddSections(ZipArchive archive, string name, Guid userId, CancellationToken cancellationToken)
    {
        await using var entry = await archive.CreateEntry(name, CompressionLevel.Fastest).OpenAsync(cancellationToken);
        await using var json = new Utf8JsonWriter(entry, Readable);
        json.WriteStartObject();
        await foreach (var section in Sections(userId).WithCancellation(cancellationToken))
        {
            json.WritePropertyName(section.Name);
            using var items = JsonDocument.Parse(section.Items ?? "[]");
            items.RootElement.WriteTo(json);
            await json.FlushAsync(cancellationToken);
        }

        json.WriteEndObject();
        await json.FlushAsync(cancellationToken);
    }

    private static async Task Add(ZipArchive archive, string name, byte[] content, CancellationToken cancellationToken)
    {
        await using var entry = await archive.CreateEntry(name, CompressionLevel.Fastest).OpenAsync(cancellationToken);
        await entry.WriteAsync(content, cancellationToken);
    }

    /// <summary>Une image à la fois : jusqu'à 60 pour un portfolio, de 2 Mo chacune au plus.</summary>
    private async Task AddImages(ZipArchive archive, Guid userId, CancellationToken cancellationToken)
    {
        var photo = await db.CvPhotos.AsNoTracking().Where(p => p.UserId == userId)
            .Select(p => new { p.Content, p.ContentType }).SingleOrDefaultAsync(cancellationToken);
        if (photo is not null)
        {
            await Add(archive, $"photos/photo.{ExtensionOf(photo.ContentType)}", photo.Content, cancellationToken);
        }

        var retouch = await db.CvPhotoRetouches.AsNoTracking().Where(p => p.UserId == userId)
            .Select(p => new { p.Content, p.ContentType }).SingleOrDefaultAsync(cancellationToken);
        if (retouch is not null)
        {
            await Add(archive, $"photos/photo-2.{ExtensionOf(retouch.ContentType)}", retouch.Content, cancellationToken);
        }

        var images = await db.PortfolioImages.AsNoTracking().Where(i => i.UserId == userId).OrderBy(i => i.ProjectId).ThenBy(i => i.Position)
            .Select(i => new { i.ProjectId, i.Position }).ToListAsync(cancellationToken);
        foreach (var image in images)
        {
            var content = await db.PortfolioImages.AsNoTracking()
                .Where(i => i.UserId == userId && i.ProjectId == image.ProjectId && i.Position == image.Position)
                .Select(i => i.Content).SingleOrDefaultAsync(cancellationToken);
            // Retirée pendant l'export.
            if (content is not null)
            {
                await Add(archive, $"portfolio/{image.ProjectId}-{image.Position}.webp", content, cancellationToken);
            }
        }
    }

    private static string ExtensionOf(string contentType) => contentType switch
    {
        "image/png" => "png",
        "image/webp" => "webp",
        _ => "jpg",
    };

    private IAsyncEnumerable<Section> Sections(Guid userId)
    {
        return db.Database.SqlQuery<Section>($"""
            SELECT 'users' AS name, (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM users t WHERE t.id = {userId})::text AS items
            UNION ALL SELECT 'ai_calls', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM ai_calls t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'ai_job_completed_steps', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM ai_job_completed_steps t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'ai_jobs', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM ai_jobs t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'cover_letter_versions', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM cover_letter_versions t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'cover_letters', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM cover_letters t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'credit_adjustments', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM credit_adjustments t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'credit_balances', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM credit_balances t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'credit_entries', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM credit_entries t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'credit_reservation_completed_steps', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM credit_reservation_completed_steps t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'credit_reservations', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM credit_reservations t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'cv_drafts', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM cv_drafts t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'cv_imports', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM cv_imports t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'cv_improvements', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM cv_improvements t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'cv_layouts', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM cv_layouts t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'cv_style_colors', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM cv_style_colors t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'cv_styles', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM cv_styles t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'daily_notices', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM daily_notices t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'deadline_reminder_optouts', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM deadline_reminder_optouts t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'empty_searches', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM empty_searches t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'global_cv_scores', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM global_cv_scores t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'global_cvs', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM global_cvs t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'hidden_offers', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM hidden_offers t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'job_alert_offers', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM job_alert_offers t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'job_alerts', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM job_alerts t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'job_application_messages', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM job_application_messages t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'job_application_sends', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM job_application_sends t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'job_application_steps', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM job_application_steps t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'job_applications', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM job_applications t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'job_offer_sheets', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM job_offer_sheets t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'job_offers', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM job_offers t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'job_search_results', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM job_search_results t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'job_search_tasks', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM job_search_tasks t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'job_searches', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM job_searches t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'obtained_postings', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM obtained_postings t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'offer_answers', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM offer_answers t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'offer_comparisons', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM offer_comparisons t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'offer_grids', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM offer_grids t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'payment_collections', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM payment_collections t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'payment_completed_steps', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM payment_completed_steps t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'payment_launches', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM payment_launches t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'payment_states', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM payment_states t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'payments', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM payments t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'portfolio_project_facts', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM portfolio_project_facts t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'portfolio_projects', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM portfolio_projects t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'portfolio_sites', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM portfolio_sites t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'portfolio_styles', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM portfolio_styles t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'portfolios', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM portfolios t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'project_descriptions', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM project_descriptions t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'public_links', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM public_links t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'push_subscriptions', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM push_subscriptions t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'referral_codes', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM referral_codes t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'referral_rewards', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM referral_rewards t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'referrals', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM referrals t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'session_completed_steps', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM session_completed_steps t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'session_states', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM session_states t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'sessions', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM sessions t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'tailored_cv_completed_steps', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM tailored_cv_completed_steps t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'tailored_cv_contents', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM tailored_cv_contents t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'tailored_cv_scores', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM tailored_cv_scores t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'tailored_cv_sources', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM tailored_cv_sources t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'tailored_cv_versions', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM tailored_cv_versions t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'tailored_cvs', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM tailored_cvs t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'user_admin_roles', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM user_admin_roles t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'user_country_changes', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM user_country_changes t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'user_deletions', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM user_deletions t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'user_emails', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM user_emails t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'user_google_identities', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM user_google_identities t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'user_registrations', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM user_registrations t WHERE t.user_id = {userId})::text
            UNION ALL SELECT 'written_messages', (SELECT jsonb_agg(to_jsonb(t) - {Hidden}) FROM written_messages t WHERE t.user_id = {userId})::text
            """).AsAsyncEnumerable();
    }

    private sealed class Section
    {
        public string Name { get; set; } = "";
        public string? Items { get; set; }
    }
}