using CvIa.Application.Billing.Commands.SettlePayment;
using CvIa.Application.Billing.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Billing.Errors;

namespace CvIa.Api.Billing;

/// <summary>
/// Un webhook de fournisseur devient <see cref="SettlePaymentCommand"/> : le fournisseur nommé dans la route vérifie la signature et lit
/// le corps brut (UC-023 R8). Fournisseur inconnu : 404. Signature fausse : 401, rien n'est changé. Rien à terminer : <c>null</c>.
/// </summary>
internal static class PaymentWebhooks
{
    /// <summary>Un webhook tient en quelques centaines d'octets : au-delà, il est refusé sans être lu.</summary>
    public const int MaxBodyBytes = 16 * 1024;

    /// <summary>Un paiement que nous ne connaissons pas est accepté et noté : le renvoyer n'y changerait rien.</summary>
    public static async Task Receive(
        string providerName, HttpRequest request, IPaymentProviders providers, ICommandDispatcher commands, IPaymentAlerts alerts,
        CancellationToken cancellationToken)
    {
        if (await ToCommand(providerName, request, providers, cancellationToken) is not { } command)
        {
            return;
        }

        try
        {
            await commands.Send(command, cancellationToken);
        }
        catch (PaymentNotFound)
        {
            if (command.Outcome.IsConfirmed)
            {
                alerts.PaidWithoutCredit(command.PaymentId);
            }
            else
            {
                alerts.AnswerForUnknownPayment(command.PaymentId);
            }
        }
    }

    private static async Task<SettlePaymentCommand?> ToCommand(string providerName, HttpRequest request, IPaymentProviders providers, CancellationToken cancellationToken)
    {
        var provider = providers.Find(providerName) ?? throw new PaymentNotFound();
        if (request.ContentLength > MaxBodyBytes)
        {
            throw new PaymentWebhookInvalid();
        }

        using var buffer = new MemoryStream();
        var chunk = new byte[4096];
        int read;
        while ((read = await request.Body.ReadAsync(chunk, cancellationToken)) > 0)
        {
            if (buffer.Length + read > MaxBodyBytes)
            {
                throw new PaymentWebhookInvalid();
            }

            buffer.Write(chunk, 0, read);
        }

        var headers = request.Headers.ToDictionary(h => h.Key, h => h.Value.ToString(), StringComparer.OrdinalIgnoreCase);
        var notification = await provider.ReadNotification(headers, buffer.ToArray(), cancellationToken);
        return notification is null
            ? null
            : new SettlePaymentCommand(notification.PaymentId, provider.Name, notification.ProviderRef, notification.Outcome, $"webhook:{provider.Name}");
    }
}