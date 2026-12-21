using System.Text.Json;

using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;

namespace CvIa.IntegrationTests.Infrastructure;

/// <summary>Un vrai Mailpit dans Docker : les e-mails envoyés par SMTP se relisent par son API REST.</summary>
public sealed class MailpitFixture : IAsyncLifetime
{
    private const int SmtpPort = 1025;
    private const int WebPort = 8025;

    private readonly IContainer _container = new ContainerBuilder("axllent/mailpit:latest")
        .WithPortBinding(SmtpPort, assignRandomHostPort: true)
        .WithPortBinding(WebPort, assignRandomHostPort: true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(request => request.ForPort(WebPort).ForPath("/readyz")))
        .Build();

    public string SmtpHost => _container.Hostname;

    public int MappedSmtpPort => _container.GetMappedPublicPort(SmtpPort);

    public async ValueTask InitializeAsync() => await _container.StartAsync();

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();

    /// <summary>Le dernier message reçu pour cette adresse, ou <c>null</c>.</summary>
    public async Task<ReceivedMail?> FindMailTo(string address, CancellationToken cancellationToken)
    {
        using var http = new HttpClient { BaseAddress = new Uri($"http://{_container.Hostname}:{_container.GetMappedPublicPort(WebPort)}") };
        using var list = JsonDocument.Parse(await http.GetStringAsync("/api/v1/messages", cancellationToken));
        foreach (var message in list.RootElement.GetProperty("messages").EnumerateArray())
        {
            if (!message.GetProperty("To").EnumerateArray().Any(to => to.GetProperty("Address").GetString() == address))
            {
                continue;
            }

            var id = message.GetProperty("ID").GetString();
            using var detail = JsonDocument.Parse(await http.GetStringAsync($"/api/v1/message/{id}", cancellationToken));
            return new ReceivedMail(detail.RootElement.GetProperty("Subject").GetString()!, detail.RootElement.GetProperty("Text").GetString()!);
        }

        return null;
    }

    public sealed record ReceivedMail(string Subject, string Text);
}