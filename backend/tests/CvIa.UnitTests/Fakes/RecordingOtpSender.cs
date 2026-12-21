using CvIa.Application.Identity.Ports;

namespace CvIa.UnitTests.Fakes;

/// <summary>Garde ce qui part vers l'extérieur ; peut tomber en panne à la demande.</summary>
internal sealed class RecordingOtpSender : IOtpSender
{
    private readonly List<OtpMessage> _sent = [];

    public IReadOnlyList<OtpMessage> Sent => _sent;

    public Exception? FailWith { get; set; }

    public Task Send(OtpMessage message, CancellationToken cancellationToken)
    {
        if (FailWith is not null)
        {
            throw FailWith;
        }

        _sent.Add(message);
        return Task.CompletedTask;
    }
}