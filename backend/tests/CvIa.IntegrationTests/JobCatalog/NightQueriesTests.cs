using System.Collections.Concurrent;
using System.Data.Common;

using CvIa.Api.Shared.Operator;
using CvIa.Application.JobSearches.Commands.CountJobSearch;
using CvIa.Domain.JobSearches;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

using Npgsql;

namespace CvIa.IntegrationTests.JobCatalog;

/// <summary>Les index des lectures de la nuit et du compte à venir, et les refus de démarrage.</summary>
public sealed class NightQueriesTests(PostgresFixture postgres)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private sealed class Commands : DbCommandInterceptor
    {
        public ConcurrentQueue<(string Sql, NpgsqlParameter[] Parameters)> Seen { get; } = [];

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            Seen.Enqueue((command.CommandText, [.. command.Parameters.Cast<NpgsqlParameter>().Select(p => p.Clone())]));
            return ValueTask.FromResult(result);
        }
    }

    private static async Task<string> Explain(NightFixture night, string sql, params NpgsqlParameter[] parameters)
    {
        await using var connection = new NpgsqlConnection(night.Api.ConnectionString);
        await connection.OpenAsync(Ct);
        await using var command = connection.CreateCommand();
        command.CommandText = "SET enable_seqscan = off";
        await command.ExecuteNonQueryAsync(Ct);
        command.CommandText = "EXPLAIN " + sql;
        command.Parameters.AddRange(parameters);
        await using var reader = await command.ExecuteReaderAsync(Ct);
        var lines = new List<string>();
        while (await reader.ReadAsync(Ct))
        {
            lines.Add(reader.GetString(0));
        }

        var plan = string.Join('\n', lines);
        TestContext.Current.TestOutputHelper?.WriteLine(plan);
        return plan;
    }

    [Fact]
    public async Task The_reads_of_the_night_and_the_count_of_a_candidate_use_their_indexes()
    {
        var commands = new Commands();
        await using var night = await NightFixture.Start(postgres, commands);
        await night.Source("a.nuit.test");
        night.Site.Feed("a.nuit.test", ("/job/1", "Comptable"));
        night.Site.Structured("a.nuit.test", "/job/1", "Comptable");
        await night.Night();

        var pending = commands.Seen.First(c => c.Sql.Contains("source_page_readings x", StringComparison.Ordinal));
        var calls = commands.Seen.First(c => c.Sql.Contains("FROM ai_calls", StringComparison.Ordinal));
        var pendingPlan = await Explain(night, pending.Sql, pending.Parameters);
        var callsPlan = await Explain(night, calls.Sql, calls.Parameters);
        // UC-121 : la requête même du compte, telle que la route l'envoie.
        await night.Api.Execute("UPDATE prepared_countries SET ready_since = now() WHERE country_code = 'CM'");
        await night.Send(new CountJobSearchCommand(AdminApi.AdminId, new JobSearchQuery("Comptable", "Douala", "CM", "fr", null)));
        var count = commands.Seen.First(c => c.Sql.Contains("FILTER (WHERE p.residents_only)", StringComparison.Ordinal));
        var countPlan = await Explain(night, count.Sql, count.Parameters);

        Assert.Contains("ux_source_pages_source_url", pendingPlan, StringComparison.Ordinal);
        Assert.Contains("pk_source_page_readings", pendingPlan, StringComparison.Ordinal);
        Assert.Contains("ix_source_readings_night", callsPlan, StringComparison.Ordinal);
        Assert.Matches("ix_job_postings_(words|country_posted|visible_until)", countPlan);
        Assert.Contains("pk_obtained_postings", countPlan, StringComparison.Ordinal);
        // Comparées ligne par ligne, les marques d'un gros compte prendraient plusieurs secondes.
        Assert.Matches(@"Index Cond: \(search_words @> ARRAY\[\w+\.fingerprint\]\)", countPlan);
        Assert.DoesNotContain("Seq Scan on job_postings", countPlan, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("TimeZone", "Mars/Olympus")]
    [InlineData("StartHour", "6")]
    [InlineData("MaxSourceMinutes", "0")]
    public async Task A_wrong_night_setting_stops_the_start(string key, string value)
    {
        var error = await Assert.ThrowsAnyAsync<Exception>(async () =>
        {
            await using var night = await NightFixture.Start(postgres, settings: ($"JobCatalog:{key}", value));
        });

        Assert.Contains(key, error.ToString(), StringComparison.Ordinal);
    }

    private sealed class ProductionHost : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Production;

        public string ApplicationName { get; set; } = "CvIa.Api";

        public string ContentRootPath { get; set; } = "/";

        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    [Fact]
    public async Task The_night_is_not_run_by_hand_on_a_deployed_server()
    {
        await using var services = new ServiceCollection().AddSingleton<IHostEnvironment>(new ProductionHost()).BuildServiceProvider();
        using var output = new StringWriter();

        var exit = await OperatorCommands.Run(services, ["catalog", "night", "--now"], output, Ct);

        Assert.Equal((1, "not_here"), (exit, output.ToString().Trim()));
    }

    [Fact]
    public async Task The_demo_data_holds_130_postings_and_a_night_even_run_twice()
    {
        await using var night = await NightFixture.Start(postgres);
        using var output = new StringWriter();

        Assert.Equal(0, await OperatorCommands.Run(night.Api.Factory.Services, ["catalog", "seed-demo"], output, Ct));
        Assert.Equal(0, await OperatorCommands.Run(night.Api.Factory.Services, ["catalog", "seed-demo"], output, Ct));

        Assert.Equal((130, 3), (await night.Count("job_postings"), await night.Count("source_reading_completed_steps")));
        Assert.Equal(136, await night.Count("source_page_readings"));
        Assert.True(await night.Count("job_postings WHERE residents_only") > 0);
        Assert.True(await night.Count("job_postings WHERE posted_on IS NULL") > 0);
        // Assez longues pour être lues, sauf quelques-unes, comme sur les vrais sites.
        Assert.Equal(12, await night.Count($"job_posting_contents WHERE length(body) < {JobPosting.ShortText}"));
        // UC-121 : le compte de démonstration a des annonces obtenues et des recherches sans résultat, une seule fois.
        Assert.Equal((3, 2), (await night.Count("obtained_postings WHERE fingerprint NOT LIKE 'copy:%'"), await night.Count("empty_searches")));
        Assert.True(await night.Count("job_postings WHERE EXISTS (SELECT 1 FROM unnest(search_words) w WHERE w LIKE 'trade:%')") > 0);
    }
}