using CvIa.Application.Identity.Ports;

namespace CvIa.IntegrationTests.Infrastructure;

/// <summary>Remplace l'envoi réel de l'e-mail de confirmation : garde les messages, peut tomber en panne.</summary>
public sealed class RecordingEmailSender : IEmailSender
{
    private readonly Lock _gate = new();
    private readonly List<EmailConfirmationMessage> _sent = [];

    public IReadOnlyList<EmailConfirmationMessage> Sent { get { lock (_gate) { return [.. _sent]; } } }

    public Exception? FailWith { get; set; }

    /// <summary>Le jeton du dernier lien envoyé.</summary>
    public string LastToken => TokenOf(Sent[^1]);

    public static string TokenOf(EmailConfirmationMessage message) =>
        System.Web.HttpUtility.ParseQueryString(new Uri(message.Link).Query)["token"]!;

    public Task Send(EmailConfirmationMessage message, CancellationToken cancellationToken)
    {
        if (FailWith is not null)
        {
            throw FailWith;
        }

        lock (_gate)
        {
            _sent.Add(message);
        }

        return Task.CompletedTask;
    }
}