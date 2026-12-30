using System.Net;
using System.Text;

namespace CvIa.IntegrationTests.Infrastructure;

/// <summary>Meta simulé au niveau du transport : aucune requête ne quitte le processus.</summary>
public sealed class FakeMeta : HttpMessageHandler
{
    public const string Accepted = """{"messaging_product":"whatsapp","contacts":[{"input":"237612345678","wa_id":"237612345678"}],"messages":[{"id":"wamid.HBgL"}]}""";

    private readonly List<(HttpMethod Method, Uri Url, string? Authorization, string Body)> _requests = [];

    public IReadOnlyList<(HttpMethod Method, Uri Url, string? Authorization, string Body)> Requests => _requests;

    public Func<CancellationToken, Task<HttpResponseMessage>> Answer { get; set; } = _ => Reply(HttpStatusCode.OK, Accepted);

    public static Task<HttpResponseMessage> Reply(HttpStatusCode status, string body) =>
        Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") });

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = await request.Content!.ReadAsStringAsync(cancellationToken);
        _requests.Add((request.Method, request.RequestUri!, request.Headers.Authorization?.ToString(), body));
        return await Answer(cancellationToken);
    }
}