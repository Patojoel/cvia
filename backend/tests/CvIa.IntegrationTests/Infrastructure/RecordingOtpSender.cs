using CvIa.Application.Identity.Ports;

namespace CvIa.IntegrationTests.Infrastructure;

/// <summary>Remplace l'envoi réel : garde les messages, peut tomber en panne, peut traîner pour faire se chevaucher deux demandes.</summary>
public sealed class RecordingOtpSender : IOtpSender
{
    private readonly Lock _gate = new();
    private readonly List<OtpMessage> _sent = [];

    public IReadOnlyList<OtpMessage> Sent { get { lock (_gate) { return [.. _sent]; } } }

    public Exception? FailWith { get; set; }

    public TimeSpan Delay { get; set; }

    /// <summary>Appelé quand l'envoi a réussi, avant le retour : sert à couper la connexion du client à ce moment précis.</summary>
    public Func<Task>? AfterSend { get; set; }

    public async Task Send(OtpMessage message, CancellationToken cancellationToken)
    {
        if (Delay > TimeSpan.Zero)
        {
            await Task.Delay(Delay, cancellationToken);
        }

        if (FailWith is not null)
        {
            throw FailWith;
        }

        lock (_gate)
        {
            _sent.Add(message);
        }

        if (AfterSend is not null)
        {
            await AfterSend();
        }
    }
}