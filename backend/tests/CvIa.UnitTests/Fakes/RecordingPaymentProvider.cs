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

    public Action<PaymentCollectionRequest> OnCharge { get; set; } = _ => { };

    public bool RefusesCharge { get; set; }

    public CancellationToken ChargeToken { get; private set; }

    public string Name => name;

    /// <summary>Les opérateurs que l'agrégateur a activés, « CM:mtn_momo ».</summary>
    public HashSet<string> Activated { get; } = [];

    public int ActivationChecks { get; private set; }

    public Task<bool> IsActivated(string countryCode, PaymentMethod method, CancellationToken cancellationToken)
    {
        ActivationChecks++;
        return IsDown ? throw new PaymentUnavailable() : Task.FromResult(Activated.Contains($"{countryCode}:{PaymentMethodCodes.Of(method)}"));
    }

    public IPaymentProvider? Find(string providerName) => providerName == name ? this : null;

    public Task<string> Prepare(PaymentCollectionRequest request, CancellationToken cancellationToken)
    {
        if (IsDown)
        {
            throw new PaymentUnavailable();
        }

        OnRequest(request);
        return Task.FromResult($"ref-{request.PaymentId:N}");
    }

    public Task Charge(PaymentCollectionRequest request, string providerRef, CancellationToken cancellationToken)
    {
        ChargeToken = cancellationToken;
        OnCharge(request);
        if (RefusesCharge)
        {
            throw new PaymentUnavailable();
        }

        _requested.Add(request);
        return Task.CompletedTask;
    }

    public Task<PaymentOutcome?> GetOutcome(Guid paymentId, string providerRef, CancellationToken cancellationToken) =>
        Task.FromResult<PaymentOutcome?>(null);

    public Task<PaymentNotification?> ReadNotification(IReadOnlyDictionary<string, string> headers, byte[] body, CancellationToken cancellationToken) =>
        throw new PaymentWebhookInvalid();
}