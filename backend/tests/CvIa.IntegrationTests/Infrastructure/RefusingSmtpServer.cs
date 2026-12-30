using System.Collections.Concurrent;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace CvIa.IntegrationTests.Infrastructure;

/// <summary>
/// Un serveur SMTP d'une seule conversation, qui refuse l'identification ou le destinataire avec la réponse donnée. Il annonce
/// les extensions demandées ; STARTTLS vient avec un certificat fabriqué ici, que personne ne reconnaît.
/// </summary>
public sealed class RefusingSmtpServer : IDisposable
{
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly CancellationTokenSource _stop = new();

    public RefusingSmtpServer(string refusedCommand, string refusal, params string[] extensions)
    {
        _listener.Start();
        _ = Serve(refusedCommand, refusal, extensions, _stop.Token);
    }

    /// <summary>Ce que le client a envoyé en clair.</summary>
    public ConcurrentQueue<string> Received { get; } = new();

    public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

    public void Dispose()
    {
        _stop.Cancel();
        _stop.Dispose();
        _listener.Dispose();
    }

    private async Task Serve(string refusedCommand, string refusal, string[] extensions, CancellationToken cancellationToken)
    {
        using var client = await _listener.AcceptTcpClientAsync(cancellationToken);
        await using var stream = client.GetStream();
        using var reader = new StreamReader(stream, Encoding.ASCII);
        await using var writer = new StreamWriter(stream, Encoding.ASCII) { NewLine = "\r\n", AutoFlush = true };

        await writer.WriteLineAsync("220 test ESMTP");
        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            Received.Enqueue(line);
            if (extensions.Contains("STARTTLS") && line.StartsWith("STARTTLS", StringComparison.OrdinalIgnoreCase))
            {
                await writer.WriteLineAsync("220 go");
                using var certificate = SelfSigned();
                await using var secured = new SslStream(stream, leaveInnerStreamOpen: true);
                await secured.AuthenticateAsServerAsync(new SslServerAuthenticationOptions { ServerCertificate = certificate }, cancellationToken);
                return;
            }

            var reply = line.StartsWith(refusedCommand, StringComparison.OrdinalIgnoreCase) ? refusal
                : line.StartsWith("EHLO", StringComparison.OrdinalIgnoreCase) ? $"250-test\r\n{string.Concat(extensions.Select(e => $"250-{e}\r\n"))}250 AUTH PLAIN"
                : line.StartsWith("QUIT", StringComparison.OrdinalIgnoreCase) ? "221 bye"
                : line.StartsWith("AUTH", StringComparison.OrdinalIgnoreCase) ? "235 2.7.0 accepted"
                : "250 OK";
            await writer.WriteLineAsync(reply);
        }
    }

    private static X509Certificate2 SelfSigned()
    {
        using var key = RSA.Create(2048);
        using var certificate = new CertificateRequest("CN=127.0.0.1", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1)
            .CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        // Repasse par un PFX : sur Windows et macOS, une clé éphémère ne sert pas à un serveur TLS.
        return X509CertificateLoader.LoadPkcs12(certificate.Export(X509ContentType.Pfx), password: null);
    }
}