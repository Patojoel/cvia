using CvIa.Application.Identity.Ports;

namespace CvIa.UnitTests.Fakes;

/// <summary>Garde ce qui part vers l'extérieur ; peut tomber en panne à la demande.</summary>
internal sealed class RecordingOtpSender : IOtpSender
{
    private readonly List<OtpMessage> _sent = [];

    public IReadOnlyList<OtpMessage> Sent => _sent;

    public Exception? FailWith { get; set; }

    /// <summary>Ce qui se passe pendant que le fournisseur n'a pas encore répondu.</summary>
    public Func<OtpMessage, Task>? BeforeAnswer { get; set; }

    public async Task Send(OtpMessage message, CancellationToken cancellationToken)
    {
        if (BeforeAnswer is not null)
        {
            await BeforeAnswer(message);
        }

        if (FailWith is not null)
        {
            throw FailWith;
        }

        _sent.Add(message);
    }
}