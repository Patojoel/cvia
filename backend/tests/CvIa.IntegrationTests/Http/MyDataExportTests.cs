using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.Json;

using CvIa.Domain.Shared.Errors;
using CvIa.Infrastructure.DataExport;
using CvIa.Infrastructure.Shared.Persistence;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.EntityFrameworkCore;

namespace CvIa.IntegrationTests.Http;

/// <summary>UC-107 en E2E : un compte télécharge tout ce que le service garde sur lui, et rien d'un autre.</summary>
public sealed class MyDataExportTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string Export = "/api/v1/me/data-export";

    private static readonly string ChosenColumns = Path.Combine(AppContext.BaseDirectory, "Http", "MyDataExport.columns.txt");

    private CandidateApi _api = null!;

    public async ValueTask InitializeAsync() => _api = await CandidateApi.Start(postgres, new DateTimeOffset(2026, 12, 25, 9, 0, 0, TimeSpan.Zero));

    public async ValueTask DisposeAsync() => await _api.DisposeAsync();

    [Fact]
    public async Task UC107_R1_the_archive_holds_the_account_the_cv_and_the_credits()
    {
        var access = await _api.SignUpWithGlobalCv();

        var files = await Download(access);

        var data = Json(files, "mes-donnees.json");
        Assert.Equal("+237612345678", data.GetProperty("users")[0].GetProperty("phone_number").GetString());
        Assert.Equal("Awa Ngono", data.GetProperty("global_cvs")[0].GetProperty("content").GetProperty("identity").GetProperty("fullName").GetString());
        Assert.Equal("welcome_bonus", data.GetProperty("credit_entries")[0].GetProperty("kind").GetString());
        Assert.Contains("mes-donnees.json", Encoding.UTF8.GetString(files["LISEZ-MOI.txt"]), StringComparison.Ordinal);
    }

    [Fact]
    public async Task UC107_R1_the_photo_is_a_file_of_the_archive()
    {
        var access = await _api.SignUpWithGlobalCv();
        var photo = new byte[] { 1, 2, 3 };
        var userId = await _api.UserId(access);
        await _api.Db(db => db.Database.ExecuteSqlAsync(
            $"INSERT INTO cv_photos (user_id, content, content_type, uploaded_at, version) VALUES ({userId}, {photo}, 'image/jpeg', now(), 0)",
            TestContext.Current.CancellationToken));

        var files = await Download(access);

        Assert.Equal(photo, files["photos/photo.jpg"]);
    }

    [Fact]
    public async Task UC107_R2_nothing_of_another_account_is_in_it()
    {
        var access = await _api.SignUpWithGlobalCv();
        var other = await _api.SignUpWithGlobalCv("677889900");
        var filleul = await _api.UserId(other);
        var parrain = await _api.UserId(access);
        // UC-106 : le mouvement du parrain garde le compte du filleul comme source.
        await _api.Db(db => db.Database.ExecuteSqlAsync(
            $"INSERT INTO credit_entries (id, user_id, kind, amount, created_at, source_id) VALUES ({Guid.CreateVersion7()}, {parrain}, 'referral_bonus', 5, now(), {filleul})",
            TestContext.Current.CancellationToken));

        var text = Encoding.UTF8.GetString((await Download(access))["mes-donnees.json"]);

        Assert.Contains("referral_bonus", text, StringComparison.Ordinal);
        Assert.DoesNotContain(filleul.ToString(), text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("677889900", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task UC107_R3_no_secret_of_the_service_is_in_it()
    {
        var access = await _api.SignUpWithGlobalCv();
        await _api.Expect(HttpStatusCode.NoContent, access, HttpMethod.Put, $"/api/v1/me/push-subscriptions/{Guid.CreateVersion7()}",
            new { endpoint = "https://fcm.googleapis.com/fcm/send/telephone-awa" });

        var text = Encoding.UTF8.GetString((await Download(access))["mes-donnees.json"]);

        Assert.Contains("push_subscriptions", text, StringComparison.Ordinal);
        Assert.DoesNotContain("telephone-awa", text, StringComparison.Ordinal);
        Assert.DoesNotContain("token_hash", text, StringComparison.Ordinal);
        Assert.DoesNotContain("idempotency_key", text, StringComparison.Ordinal);
        Assert.DoesNotContain("\"token\"", text, StringComparison.Ordinal);
        Assert.DoesNotContain("\"referral_code\"", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task UC107_the_archive_is_in_the_language_of_the_account()
    {
        var access = await _api.SignUpWithGlobalCv();
        await _api.Sql("UPDATE users SET ui_language = 'en'");

        var files = await Download(access);

        Assert.Equal(["README.txt", "my-data.json"], files.Keys.Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task UC107_a_visitor_exports_nothing() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await _api.Send(access: null, HttpMethod.Get, Export)).StatusCode);

    /// <summary>R4 : une table nouvelle qui appartient à un compte est exportée, ou écartée en disant pourquoi.</summary>
    [Fact]
    public async Task UC107_R4_every_table_of_an_account_is_exported_or_left_out_on_purpose()
    {
        var owned = await _api.Db(db => Task.FromResult(db.Model.GetEntityTypes()
            .Where(entity => entity.FindProperty("UserId") is not null)
            .Select(entity => entity.GetTableName()!)
            .ToHashSet(StringComparer.Ordinal)));
        var access = await _api.SignUp();
        var exported = Json(await Download(access), "mes-donnees.json").EnumerateObject().Select(section => section.Name);

        var known = exported.Concat(SqlMyDataArchive.NotInTheJson.Keys).ToHashSet(StringComparer.Ordinal);

        Assert.NotEmpty(owned);
        Assert.Empty(owned.Except(known, StringComparer.Ordinal));
    }

    /// <summary>
    /// R3 : une colonne nouvelle peut être un secret ou désigner quelqu'un d'autre. L'exporter se décide : l'ajouter à la liste, ou à
    /// <see cref="SqlMyDataArchive.Hidden"/>.
    /// </summary>
    [Fact]
    public async Task UC107_R3_every_exported_column_was_chosen()
    {
        var hidden = SqlMyDataArchive.Hidden.ToHashSet(StringComparer.Ordinal);
        var columns = await _api.Db(db => Task.FromResult(db.Model.GetEntityTypes()
            .Where(entity => entity.GetTableName() == "users"
                || (entity.FindProperty("UserId") is not null && !SqlMyDataArchive.NotInTheJson.ContainsKey(entity.GetTableName()!)))
            .SelectMany(entity => entity.GetProperties().Select(property => (Table: entity.GetTableName(), Column: property.GetColumnName())))
            .Where(column => !hidden.Contains(column.Column))
            .Select(column => $"{column.Table}.{column.Column}")
            .Order(StringComparer.Ordinal)
            .ToList()));

        Assert.Equal(await File.ReadAllLinesAsync(ChosenColumns, TestContext.Current.CancellationToken), columns);
    }

    [Fact]
    public async Task UC107_the_archives_are_made_one_at_a_time()
    {
        using var limit = new DataExportLimit(TimeSpan.FromMilliseconds(20));
        var first = new TaskCompletionSource<int>();
        var running = limit.Run(() => first.Task, TestContext.Current.CancellationToken);

        await Assert.ThrowsAsync<ServerBusy>(() => limit.Run(() => Task.FromResult(2), TestContext.Current.CancellationToken));

        first.SetResult(1);
        Assert.Equal(1, await running);
        Assert.Equal(3, await limit.Run(() => Task.FromResult(3), TestContext.Current.CancellationToken));
    }

    private async Task<Dictionary<string, byte[]>> Download(string access)
    {
        var content = await _api.Download(access, Export, "application/zip");
        using var archive = new ZipArchive(new MemoryStream(content), ZipArchiveMode.Read);
        var files = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        foreach (var entry in archive.Entries)
        {
            using var copy = new MemoryStream();
            await using var stream = await entry.OpenAsync(TestContext.Current.CancellationToken);
            await stream.CopyToAsync(copy, TestContext.Current.CancellationToken);
            files[entry.FullName] = copy.ToArray();
        }

        return files;
    }

    private static JsonElement Json(Dictionary<string, byte[]> files, string name) => JsonDocument.Parse(files[name]).RootElement;
}