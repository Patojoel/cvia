using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

using CvIa.Application.Cv;
using CvIa.Application.Cv.Ports;
using CvIa.Application.Identity.Ports;
using CvIa.Domain.Cv;
using CvIa.Infrastructure.Ai.Jobs;
using CvIa.Infrastructure.Cv.Assistant;
using CvIa.Infrastructure.Cv.Persistence;
using CvIa.Infrastructure.Identity.Persistence;
using CvIa.Infrastructure.Shared.Outbox;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;

namespace CvIa.IntegrationTests.Infrastructure;

/// <summary>
/// L'API sur une base migrée, l'heure et l'assistant de test, avec les gestes d'un candidat : se connecter, avoir un CV global, appeler une
/// route. Les tâches de fond ne tournent pas toutes seules (<see cref="RunJobs"/>, <see cref="Relay"/>).
/// </summary>
public sealed class CandidateApi : IAsyncDisposable
{
    private readonly RecordingOtpSender _otp = new();

    private CandidateApi(
        string connectionString, DateTimeOffset start, Action<IServiceCollection>? configureServices, Dictionary<string, string>? settings)
    {
        Time = new FakeTimeProvider(start);
        Factory = new CvIaApiFactory(connectionString, configureServices: services =>
        {
            services.RemoveAll<IOtpSender>();
            services.AddSingleton<IOtpSender>(_otp);
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Time);
            services.RemoveAll<ICvAssistant>();
            services.AddSingleton(_ => InterruptibleCvAssistant.Around(new ScriptedCvAssistant()));
            services.RemoveAll<IHostedService>();
            configureServices?.Invoke(services);
        }, settings: settings);
    }

    public CvIaApiFactory Factory { get; }

    public FakeTimeProvider Time { get; }

    /// <summary>Un CV complet : l'état civil, le téléphone et un référent, à ne jamais montrer à un inconnu.</summary>
    public static CvDocument GlobalCv { get; } = CvDocument.Empty with
    {
        Identity = new CvIdentity("Awa Ngono", "Aide-comptable", "Douala", "699112233", "awa@exemple.test")
        {
            BirthDate = "1998-04-12",
            Nationality = "Camerounaise",
            MaritalStatus = "single",
        },
        Summary = "Aide-comptable depuis 2021.",
        Experiences = [new CvExperience("Aide-comptable", "Sotraco", "Douala", "2021-01", "", ["Saisie des factures sur Sage"])],
        Skills = ["Sage", "Excel"],
        Referees = [new CvReferee("Paul Mbarga", "Chef comptable", "Sotraco", "677000000, paul@exemple.test")],
    };

    public static async Task<CandidateApi> Start(
        PostgresFixture postgres, DateTimeOffset start, Action<IServiceCollection>? configureServices = null,
        Dictionary<string, string>? settings = null, bool simulatedPayments = true, string connectionOptions = "") =>
        new(await postgres.CreateMigratedDatabase(simulatedPayments) + connectionOptions, start, configureServices, settings);

    public ValueTask DisposeAsync() => Factory.DisposeAsync();

    public async Task<string> SignUp(string nationalNumber = "612345678", string? referralCode = null)
    {
        using var client = Client();
        using var request = Request(null, HttpMethod.Post, "/api/v1/auth/otp/request", Json(new
        {
            countryCode = "CM",
            nationalNumber,
            channel = "whatsapp",
            uiLanguage = "fr",
            termsVersion = CvIaApiFactory.TermsVersion,
        }));
        using var requested = await client.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, requested.StatusCode);
        using var verify = Request(null, HttpMethod.Post, "/api/v1/auth/otp/verify", referralCode is null
            ? Json(new { phoneNumber = $"+237{nationalNumber}", code = _otp.Sent[^1].Code })
            : Json(new { phoneNumber = $"+237{nationalNumber}", code = _otp.Sent[^1].Code, referralCode }));
        verify.Headers.Add("Cookie", Cookie(requested, "cvia_device"));
        using var verified = await client.SendAsync(verify, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, verified.StatusCode);
        await Relay();
        return Cookie(verified, "cvia_at");
    }

    public async Task<string> SignUpWithGlobalCv(string nationalNumber = "612345678")
    {
        var access = await SignUp(nationalNumber);
        var userId = await UserId(access);
        await Db(async db =>
        {
            db.GlobalCvs.Add(new GlobalCvRecord
            {
                Id = Guid.CreateVersion7(),
                UserId = userId,
                Content = CvDocumentJson.Serialize(GlobalCv),
                SchemaVersion = CvDocument.SchemaVersion,
                UpdatedAt = Time.GetUtcNow(),
            });
            return await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        });
        return access;
    }

    public async Task VerifyEmail(string access, string email)
    {
        var userId = await UserId(access);
        await Db(async db =>
        {
            db.UserEmails.Add(new UserEmailRecord { UserId = userId, Email = email, VerifiedAt = Time.GetUtcNow() });
            return await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        });
    }

    public async Task<Guid> UserId(string access) => (await Read(access, "/api/v1/me")).GetProperty("id").GetGuid();

    public async Task<int> Balance(string access) => (await Read(access, "/api/v1/me/credits")).GetProperty("balance").GetInt32();

    public async Task<JsonElement> Read(string? access, string url)
    {
        using var response = await Send(access, HttpMethod.Get, url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await Body(response);
    }

    public async Task<byte[]> Download(string? access, string url, string contentType)
    {
        using var response = await Send(access, HttpMethod.Get, url);
        Assert.Equal((HttpStatusCode.OK, contentType), (response.StatusCode, response.Content.Headers.ContentType?.MediaType));
        return await response.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Envoie <paramref name="body"/> et vérifie le code de la réponse.</summary>
    public async Task<JsonElement> Expect(HttpStatusCode status, string? access, HttpMethod method, string url, object? body = null, string? key = null)
    {
        using var response = await Send(access, method, url, body, key);
        Assert.Equal(status, response.StatusCode);
        return status == HttpStatusCode.NoContent ? default : await Body(response);
    }

    public async Task Refused(HttpStatusCode status, string code, string? access, HttpMethod method, string url, object? body = null, string? key = null)
    {
        var problem = await Expect(status, access, method, url, body, key);
        Assert.Equal(code, problem.GetProperty("code").GetString());
    }

    public async Task<HttpResponseMessage> Send(string? access, HttpMethod method, string url, object? body = null, string? key = null)
    {
        using var client = Client();
        using var request = Request(access, method, url, body is null ? null : Json(body));
        if (key is not null)
        {
            request.Headers.Add("Idempotency-Key", key);
        }

        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    public async Task<HttpResponseMessage> Upload(
        string access, string url, string field, byte[] content, HttpMethod? method = null, string? key = null)
    {
        using var client = Client();
        using var request = Request(access, method ?? HttpMethod.Put, url, null);
        if (key is not null)
        {
            request.Headers.Add("Idempotency-Key", key);
        }

        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        request.Content = new MultipartFormDataContent { { file, field, "fichier.bin" } };
        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    public async Task Relay() => await Factory.Services.GetRequiredService<OutboxProcessor>().ProcessBatch(TestContext.Current.CancellationToken);

    public Task<int> RunJobs() => Factory.Services.GetRequiredService<AiJobRunner>().RunOnce(TestContext.Current.CancellationToken);

    /// <summary>L'assistant ne répond plus à cette action (<c>nameof(ICvAssistant.…)</c>).</summary>
    public void BreakAssistant(string action) => ((InterruptibleCvAssistant)Factory.Services.GetRequiredService<ICvAssistant>()).Down.Add(action);

    public async Task<T> Db<T>(Func<CvIaDbContext, Task<T>> use)
    {
        using var scope = Factory.Services.CreateScope();
        return await use(scope.ServiceProvider.GetRequiredService<CvIaDbContext>());
    }

    public Task<int> Sql(string sql) => Db(db => db.Database.ExecuteSqlRawAsync(sql, TestContext.Current.CancellationToken));

    public static async Task<JsonElement> Body(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        return JsonDocument.Parse(text.Length == 0 ? "{}" : text).RootElement.Clone();
    }

    private HttpClient Client() => Factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

    private static string Json(object body) => JsonSerializer.Serialize(body, JsonSerializerOptions.Web);

    private static string Cookie(HttpResponseMessage response, string name) =>
        response.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith($"{name}=", StringComparison.Ordinal)).Split(';')[0];

    private static HttpRequestMessage Request(string? access, HttpMethod method, string url, string? json)
    {
        var request = new HttpRequestMessage(method, url);
        if (json is not null)
        {
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }

        request.Headers.Add("X-CvIa-Request", "1");
        if (access is not null)
        {
            request.Headers.Add("Cookie", access);
        }

        return request;
    }
}