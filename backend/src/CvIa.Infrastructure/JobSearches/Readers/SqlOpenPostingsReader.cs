using System.Diagnostics;
using System.Text.Json;

using CvIa.Application.JobSearches.Ports;
using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobOffers;
using CvIa.Domain.JobSearches;
using CvIa.Domain.JobSearches.Errors;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

using Npgsql;

using NpgsqlTypes;

namespace CvIa.Infrastructure.JobSearches.Readers;

/// <summary>
/// UC-121 : notre base d'annonces, moins celles que ce compte a obtenues : par l'une de leurs empreintes, par la marque d'une copie sans
/// ville, ou par le fournisseur à l'adresse d'une de leurs pages, quand il écrit l'employeur autrement. Le compte et la liste partagent <see cref="Where"/> : le nombre annoncé est
/// celui qui est donné. Dans la transaction d'une commande, le délai est borné.
/// </summary>
internal sealed partial class SqlOpenPostingsReader(CvIaDbContext db, ILogger<SqlOpenPostingsReader> logger) : IOpenPostings
{
    private const int SlowMilliseconds = 200;

    private const string Mine = """
        WITH mine AS (
            SELECT f.posting_id
            FROM obtained_postings o
            JOIN job_posting_fingerprints f ON f.fingerprint = o.fingerprint
            WHERE o.user_id = @user
            UNION
            SELECT c.id
            FROM obtained_postings o
            JOIN job_postings c ON c.search_words @> ARRAY[o.fingerprint]
            WHERE o.user_id = @user AND o.fingerprint LIKE 'copy:%'
            UNION
            SELECT r.posting_id
            FROM job_search_results x
            JOIN source_pages g ON g.url IN (x.posting->>'url', (x.posting->>'url') || '/')
            JOIN source_page_readings r ON r.page_id = g.id AND r.posting_id IS NOT NULL
            WHERE x.user_id = @user AND x.posting->>'sheet' IS NULL)
        """;

    // Le pays est en char(2) : comparé à du texte, son index ne servirait plus.
    private const string Where = """
        WHERE p.country_code = ANY(@countries::char(2)[])
          AND (NOT @remote OR p.is_remote)
          AND (NOT @by_any OR p.search_words && @any OR (@or_all AND p.search_words @> @words))
          AND (NOT @by_all OR p.search_words @> @all)
          AND (NOT @by_contract OR p.search_words @> ARRAY[@contract]
               OR NOT EXISTS (SELECT 1 FROM unnest(p.search_words) w WHERE w LIKE 'contract:%'))
          AND p.visible_until >= @today
          AND (p.posted_on IS NULL OR p.posted_on BETWEEN @from AND @to)
          AND NOT EXISTS (SELECT 1 FROM mine m WHERE m.posting_id = p.id)
          AND (NOT @by_night OR p.id = ANY(ARRAY(SELECT n.posting_id FROM job_posting_contents n WHERE n.added_on = @night)))
          AND (NOT @by_id OR p.id = ANY(@ids))
        """;

    private const string CountSql = $"""
        {Mine}
        SELECT count(*)::int AS offers, count(*) FILTER (WHERE p.residents_only)::int AS residents_only
        FROM job_postings p
        {Where}
        """;

    // La page d'origine avant une copie, sinon la copie la plus récente. Une page porte l'annonce de sa dernière lecture.
    private const string ListSql = $"""
        {Mine},
        chosen AS (
            SELECT p.id, p.country_code::text AS country_code, p.posted_on, p.residents_only, p.is_remote
            FROM job_postings p
            {Where}
            ORDER BY p.posted_on DESC NULLS LAST, p.id DESC
            LIMIT @take)
        SELECT c.id, c.country_code, c.posted_on, c.residents_only AS is_residents_only, c.is_remote, t.sheet::text AS sheet, t.body, t.salary,
               k.email, k.phone,
               (SELECT g.url
                FROM source_page_readings r
                JOIN source_pages g ON g.id = r.page_id
                WHERE r.posting_id = c.id
                  AND NOT EXISTS (SELECT 1 FROM source_page_readings n WHERE n.page_id = r.page_id AND n.night > r.night)
                ORDER BY (r.reason IS NOT DISTINCT FROM 'copy'), r.night DESC, g.url
                LIMIT 1) AS url,
               ARRAY(SELECT f.fingerprint FROM job_posting_fingerprints f WHERE f.posting_id = c.id ORDER BY f.fingerprint) AS fingerprints
        FROM chosen c
        JOIN job_posting_contents t ON t.posting_id = c.id
        LEFT JOIN job_posting_contacts k ON k.posting_id = c.id
        ORDER BY c.posted_on DESC NULLS LAST, c.id DESC
        """;

    private const string IdsSql = $"""
        {Mine}
        SELECT p.id AS "Value"
        FROM job_postings p
        {Where}
        ORDER BY p.posted_on DESC NULLS LAST, p.id DESC
        LIMIT @take
        """;

    private static readonly JsonSerializerOptions Sheet = new(JsonSerializerDefaults.Web);

    public async Task<IReadOnlyList<string>> ReadyCountries(CancellationToken cancellationToken) =>
        await db.Database.SqlQuery<string>(
                $"""SELECT country_code::text AS "Value" FROM prepared_countries WHERE ready_since IS NOT NULL ORDER BY position""")
            .ToListAsync(cancellationToken);

    public async Task<OpenPostingsTotals> Count(Guid userId, OpenPostingsCriteria criteria, CancellationToken cancellationToken)
    {
        var rows = await Bounded(
            "open_postings_count",
            () => db.Database.SqlQueryRaw<TotalsRow>(CountSql, Parameters(userId, criteria)).ToListAsync(cancellationToken),
            cancellationToken);
        return new OpenPostingsTotals(rows[0].Offers, rows[0].ResidentsOnly);
    }

    public async Task<IReadOnlyList<OpenPosting>> List(
        Guid userId, OpenPostingsCriteria criteria, int take, CancellationToken cancellationToken)
    {
        object[] parameters = [.. Parameters(userId, criteria), new NpgsqlParameter("take", take)];
        var rows = await Bounded(
            "open_postings_list",
            () => db.Database.SqlQueryRaw<PostingRow>(ListSql, parameters).ToListAsync(cancellationToken),
            cancellationToken);
        return [.. rows.Select(ToPosting)];
    }

    public async Task<IReadOnlyList<Guid>> Ids(
        Guid userId, OpenPostingsCriteria criteria, int take, CancellationToken cancellationToken)
    {
        object[] parameters = [.. Parameters(userId, criteria), new NpgsqlParameter("take", take)];
        return await Bounded(
            "open_postings_ids",
            () => db.Database.SqlQueryRaw<Guid>(IdsSql, parameters).ToListAsync(cancellationToken),
            cancellationToken);
    }

    private static OpenPosting ToPosting(PostingRow row)
    {
        var sheet = JsonSerializer.Deserialize<JobOfferSheet>(row.Sheet, Sheet)!;
        return new OpenPosting(
            row.Id,
            row.PostedOn,
            row.IsResidentsOnly,
            row.IsRemote,
            sheet,
            row.Body,
            row.Salary,
            // Un contact contesté laisse une ligne vide : ce n'est pas un contact.
            string.IsNullOrWhiteSpace(row.Email) ? null : row.Email,
            string.IsNullOrWhiteSpace(row.Phone) ? null : row.Phone,
            row.Url,
            row.Fingerprints)
        {
            Copies = PostingCopyMarks.Of(row.CountryCode, sheet.Title, sheet.Company, sheet.Location),
        };
    }

    private static object[] Parameters(Guid userId, OpenPostingsCriteria criteria) =>
    [
        new NpgsqlParameter("user", userId),
        Texts("countries", criteria.Countries),
        new NpgsqlParameter("remote", criteria.IsRemote),
        new NpgsqlParameter("by_any", criteria.AnyOf.Count > 0),
        Texts("any", criteria.AnyOf),
        new NpgsqlParameter("or_all", criteria.OrAllOf.Count > 0),
        Texts("words", criteria.OrAllOf),
        new NpgsqlParameter("by_all", criteria.AllOf.Count > 0),
        Texts("all", criteria.AllOf),
        new NpgsqlParameter("by_contract", criteria.ContractType.Length > 0),
        new NpgsqlParameter("contract", CatalogSearchWords.Contract(criteria.ContractType)),
        new NpgsqlParameter("today", criteria.Today),
        new NpgsqlParameter("from", criteria.From),
        new NpgsqlParameter("to", criteria.To),
        new NpgsqlParameter("by_night", criteria.AddedOn is not null),
        new NpgsqlParameter("night", criteria.AddedOn ?? criteria.Today),
        new NpgsqlParameter("by_id", criteria.Only is not null),
        new NpgsqlParameter("ids", NpgsqlDbType.Array | NpgsqlDbType.Uuid) { Value = criteria.Only?.ToArray() ?? [] },
    ];

    private static NpgsqlParameter Texts(string name, IReadOnlyList<string> values) =>
        new(name, NpgsqlDbType.Array | NpgsqlDbType.Text) { Value = values.ToArray() };

    // UC-121 : 2 secondes au plus, puis un refus ; au-delà de 200 ms, le nom et la durée au journal, jamais les valeurs.
    private async Task<T> Bounded<T>(string name, Func<Task<T>> read, CancellationToken cancellationToken)
    {
        // La lecture des alertes passe hors transaction : le délai vaut alors pour sa connexion, tenue ouverte et remise à zéro à la fin.
        if (db.Database.CurrentTransaction is null)
        {
            await db.Database.OpenConnectionAsync(cancellationToken);
            try
            {
                await db.Database.ExecuteSqlAsync($"SET statement_timeout = 2000", cancellationToken);
                var result = await Timed(name, read);
                await db.Database.ExecuteSqlAsync($"RESET statement_timeout", cancellationToken);
                return result;
            }
            finally
            {
                await db.Database.CloseConnectionAsync();
            }
        }

        await db.Database.ExecuteSqlAsync($"SET LOCAL statement_timeout = 2000", cancellationToken);
        var kept = await Timed(name, read);
        await db.Database.ExecuteSqlAsync($"SET LOCAL statement_timeout TO DEFAULT", cancellationToken);
        return kept;
    }

    private async Task<T> Timed<T>(string name, Func<Task<T>> read)
    {
        var started = Stopwatch.GetTimestamp();
        try
        {
            return await read();
        }
        catch (PostgresException error) when (error.SqlState == PostgresErrorCodes.QueryCanceled)
        {
            throw new JobSearchBusy();
        }
        finally
        {
            var elapsed = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
            if (elapsed > SlowMilliseconds)
            {
                LogSlow(name, (int)elapsed);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Requête lente {Query} : {ElapsedMs} ms")]
    private partial void LogSlow(string query, int elapsedMs);

    private sealed class TotalsRow
    {
        public int Offers { get; set; }
        public int ResidentsOnly { get; set; }
    }

    private sealed class PostingRow
    {
        public Guid Id { get; set; }
        public string CountryCode { get; set; } = "";
        public DateOnly? PostedOn { get; set; }
        public bool IsResidentsOnly { get; set; }
        public bool IsRemote { get; set; }
        public string Sheet { get; set; } = "";
        public string Body { get; set; } = "";
        public string? Salary { get; set; }
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? Url { get; set; }
        public string[] Fingerprints { get; set; } = [];
    }
}