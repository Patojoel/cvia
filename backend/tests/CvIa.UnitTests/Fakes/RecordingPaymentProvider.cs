using CvIa.Application.Billing.Ports;
using CvIa.Domain.Billing.Errors;
using CvIa.Domain.Billing.Payments;

namespace CvIa.UnitTests.Fakes;

/// <summary>Un fournisseur qui garde les encaissements demandés ; <see cref="IsDown"/> le rend indisponible.</summary>
internal sealed class RecordingPaymentProvider(string name = "simulator") : IPaymentProvider, IPaymentProviders
{
    private readonly List<PaymentCollectionRequest> _requested = [];

    public IReadOnlyList<PaymentCollectionRequest> Requested => _requested;

    public bool IsDown { get; set; }

    /// <summary>Appelé au lancement, avant la réponse : pour regarder ce qui est déjà enregistré.</summary>
    public Action<PaymentCollectionRequest> OnRequest { get; set; } = _ => { };

    public string Name => name;

    public IPaymentProvider? Find(string providerName) => providerName == name ? this : null;

    public Task<string> RequestCollection(PaymentCollectionRequest request, CancellationToken cancellationToken)
    {
        if (IsDown)
        {
            throw new PaymentUnavailable();
        }

        OnRequest(request);
        _requested.Add(request);
        return Task.FromResult($"ref-{request.PaymentId:N}");
    }

    public Task<PaymentOutcome?> GetOutcome(Guid paymentId, string providerRef, CancellationToken cancellationToken) =>
        Task.FromResult<PaymentOutcome?>(null);

    public PaymentNotification ReadNotification(IReadOnlyDictionary<string, string> headers, byte[] body) =>
        throw new PaymentWebhookInvalid();
}