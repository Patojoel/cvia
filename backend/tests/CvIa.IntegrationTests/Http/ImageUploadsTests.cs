using System.Net;

using CvIa.Application.Cv.Ports;
using CvIa.Application.Portfolios.Ports;
using CvIa.Domain.Portfolios;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CvIa.IntegrationTests.Http;

/// <summary>
/// Refaire une image prend du temps : un compte qui en envoie beaucoup d'un coup ne doit pas arrêter le service des autres. Les images
/// attendent ici un signal du test, à la place du vrai calcul.
/// </summary>
public sealed class ImageUploadsTests(PostgresFixture postgres)
{
    private const string Portfolio = "/api/v1/me/portfolio";
    private const string CvPhoto = "/api/v1/me/cv/photo";

    private static readonly DateTimeOffset Now = new(2026, 12, 30, 9, 0, 0, TimeSpan.Zero);

    private readonly HeldImages _images = new();

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task No_database_connection_is_held_while_an_image_is_made_again(bool isCvPhoto)
    {
        await using var api = await Start(connectionOptions: ";Maximum Pool Size=2");
        var (sender, reader) = (await api.SignUpWithGlobalCv(), await api.SignUpWithGlobalCv("698765432"));
        var projectId = await Project(api, sender);

        var uploads = Enumerable.Range(0, 2)
            .Select(_ => api.Upload(sender, isCvPhoto ? CvPhoto : Image(projectId), isCvPhoto ? "photo" : "image", [1]))
            .ToList();
        await _images.Waiting(2);
        var read = api.Send(reader, HttpMethod.Get, Portfolio);
        var first = await Task.WhenAny(read, Task.Delay(TimeSpan.FromSeconds(4), TestContext.Current.CancellationToken));
        _images.Release();
        var answers = await Task.WhenAll(uploads);

        Assert.Same(read, first);
        Assert.Equal(HttpStatusCode.OK, (await read).StatusCode);
        // Deux photos de CV au même instant : une seule gagne, l'autre peut répondre 409.
        Assert.Contains(answers, answer => answer.StatusCode == HttpStatusCode.OK);
    }

    [Fact]
    public async Task Two_images_sent_together_are_both_kept_and_made_again_once_each()
    {
        await using var api = await Start();
        var access = await api.SignUpWithGlobalCv();
        var projectId = await Project(api, access);

        var uploads = Enumerable.Range(0, 2).Select(_ => api.Upload(access, Image(projectId), "image", [1])).ToList();
        await _images.Waiting(2);
        _images.Release();
        var answers = await Task.WhenAll(uploads);

        Assert.All(answers, answer => Assert.Equal(HttpStatusCode.OK, answer.StatusCode));
        Assert.Equal(2, await api.Db(db => db.PortfolioImages.CountAsync(TestContext.Current.CancellationToken)));
        Assert.Equal(2, _images.Count);
    }

    [Fact]
    public async Task An_account_sends_two_images_at_once_and_the_next_one_may_come_back_in_a_few_seconds()
    {
        await using var api = await Start();
        var (access, other) = (await api.SignUpWithGlobalCv(), await api.SignUpWithGlobalCv("698765432"));
        var (projectId, otherProjectId) = (await Project(api, access), await Project(api, other));

        var uploads = new List<Task<HttpResponseMessage>>
        {
            api.Upload(access, Image(projectId), "image", [1]),
            api.Upload(access, CvPhoto, "photo", [1]),
        };
        await _images.Waiting(2);
        using var refused = await api.Upload(access, Image(projectId), "image", [1]);
        uploads.Add(api.Upload(other, Image(otherProjectId), "image", [1]));
        await _images.Waiting(3);
        _images.Release();
        var answers = await Task.WhenAll(uploads);
        using var later = await api.Upload(access, Image(projectId), "image", [1]);

        var problem = await CandidateApi.Body(refused);
        Assert.Equal((HttpStatusCode.TooManyRequests, "TOO_MANY_REQUESTS"), (refused.StatusCode, problem.GetProperty("code").GetString()));
        Assert.Equal((5, 5), ((int)refused.Headers.RetryAfter!.Delta!.Value.TotalSeconds, problem.GetProperty("retryAfterSeconds").GetInt32()));
        Assert.All(answers, answer => Assert.Equal(HttpStatusCode.OK, answer.StatusCode));
        Assert.Equal(HttpStatusCode.OK, later.StatusCode);
    }

    [Fact]
    public async Task Reading_ones_images_has_a_limit_per_account_and_per_minute()
    {
        await using var api = await Start(new() { ["RateLimiting:MyImagesPerUserPerMinute"] = "2" });
        var (access, other) = (await api.SignUpWithGlobalCv(), await api.SignUpWithGlobalCv("698765432"));
        var image = $"{Portfolio}/images/{Guid.CreateVersion7()}";

        await api.Expect(HttpStatusCode.NotFound, access, HttpMethod.Get, image);
        await api.Expect(HttpStatusCode.NotFound, access, HttpMethod.Get, image);

        await api.Refused(HttpStatusCode.TooManyRequests, "TOO_MANY_REQUESTS", access, HttpMethod.Get, image);
        await api.Expect(HttpStatusCode.NotFound, other, HttpMethod.Get, image);
    }

    [Theory]
    [InlineData("")]
    [InlineData("/site")]
    [InlineData("/projects/{id}")]
    [InlineData("/projects/{id}/images/{id}")]
    public async Task Removing_a_part_of_the_portfolio_counts_as_an_edit(string route)
    {
        await using var api = await Start(new() { ["RateLimiting:CvEditsPerUserPerHour"] = "1" });
        var access = await api.SignUpWithGlobalCv();
        var projectId = await Project(api, access);

        await api.Refused(HttpStatusCode.TooManyRequests, "TOO_MANY_REQUESTS", access, HttpMethod.Delete,
            Portfolio + route.Replace("{id}", projectId.ToString(), StringComparison.Ordinal));
    }

    private Task<CandidateApi> Start(Dictionary<string, string>? settings = null, string connectionOptions = "") =>
        CandidateApi.Start(postgres, Now, services =>
        {
            services.RemoveAll<IPortfolioImages>();
            services.AddSingleton<IPortfolioImages>(_images);
            services.RemoveAll<ICvPhotoImages>();
            services.AddSingleton<ICvPhotoImages>(_images);
        }, settings, connectionOptions: connectionOptions);

    private static async Task<Guid> Project(CandidateApi api, string access)
    {
        var id = Guid.CreateVersion7();
        await api.Expect(HttpStatusCode.OK, access, HttpMethod.Put, $"{Portfolio}/projects/{id}",
            new { title = "Site du salon", role = "", year = "", place = "", description = "", links = Array.Empty<string>() });
        return id;
    }

    private static string Image(Guid projectId) => $"{Portfolio}/projects/{projectId}/images/{Guid.CreateVersion7()}";

    /// <summary>Chaque image attend <see cref="Release"/> ; ensuite, elles passent toutes.</summary>
    private sealed class HeldImages : IPortfolioImages, ICvPhotoImages
    {
        private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0, 0, 0, 0, 0, 0, 0, 0];

        // Un test en échec s'arrête vite.
        private static readonly TimeSpan MaxWait = TimeSpan.FromSeconds(10);

        private readonly TaskCompletionSource _released = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _count;

        public int Count => Volatile.Read(ref _count);

        public void Release() => _released.TrySetResult();

        public async Task Waiting(int images)
        {
            for (var i = 0; i < 100 && Count < images; i++)
            {
                await Task.Delay(50, TestContext.Current.CancellationToken);
            }
        }

        public async Task<PortfolioPicture> ToWebP(byte[] content, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _count);
            await _released.Task.WaitAsync(MaxWait, cancellationToken);
            return new PortfolioPicture(content, 400, 300);
        }

        public async Task<byte[]> ToJpeg(byte[] content, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _count);
            await _released.Task.WaitAsync(MaxWait, cancellationToken);
            return Jpeg;
        }
    }
}