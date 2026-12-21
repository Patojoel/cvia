using CvIa.Application.Billing.Ports;

namespace CvIa.Infrastructure.Billing.Payments;

/// <summary>Le routeur des fournisseurs branchés, par nom (celui de <c>payment_methods.provider</c>).</summary>
internal sealed class PaymentProviders(IEnumerable<IPaymentProvider> providers) : IPaymentProviders
{
    private readonly Dictionary<string, IPaymentProvider> _byName = providers.ToDictionary(p => p.Name, StringComparer.Ordinal);

    public IPaymentProvider? Find(string name) => _byName.GetValueOrDefault(name);
}