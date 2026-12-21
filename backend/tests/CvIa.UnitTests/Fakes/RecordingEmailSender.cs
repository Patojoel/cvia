using CvIa.Application.Identity.Ports;

namespace CvIa.UnitTests.Fakes;

/// <summary>Garde les e-mails de confirmation qui partent ; peut tomber en panne à la demande.</summary>
internal sealed class RecordingEmailSender : IEmailSender
{
    private readonly List<EmailConfirmationMessage> _sent = [];

    public IReadOnlyList<EmailConfirmationMessage> Sent => _sent;

    public Exception? FailWith { get; set; }

    public Task Send(EmailConfirmationMessage message, CancellationToken cancellationToken)
    {
        if (FailWith is not null)
        {
            throw FailWith;
        }

        _sent.Add(message);
        return Task.CompletedTask;
    }
}