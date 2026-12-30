using CvIa.Application.Billing.Commands.StartPayment;
using CvIa.Application.Billing.Ports;
using CvIa.Application.Identity.Queries.GetMe;
using CvIa.Application.Identity.Queries.ListActiveCountries;
using CvIa.Application.Shared;
using CvIa.Domain.Billing.Errors;
using CvIa.Domain.Billing.Payments;

namespace CvIa.Application.Billing.Commands.RequestPayment;

/// <summary>
/// UC-023 : un rejeu de la clé rend le même paiement (R7) ; sinon numéro vérifié (R1), pack du pays relu en base (R2, R3), moyen ouvert (R4),
/// numéro payeur au format du pays (R5), fournisseur branché (R14), aucun paiement en attente (R6), numéro payeur pas trop sollicité (R15). Le paiement est enregistré ici,
/// sans référence du fournisseur : l'encaissement se lance après la validation (I1).
/// </summary>
public sealed class RequestPaymentHandler(
    IQueryDispatcher queries,
    IPaymentCatalog catalog,
    IPaymentRepository payments,
    IPayerRequests payers,
    IPaymentProviders providers,
    IIdGenerator ids,
    TimeProvider clock) : ICommandHandler<RequestPaymentCommand, RequestPaymentResponse>
{
    public async Task<RequestPaymentResponse> Handle(RequestPaymentCommand command, CancellationToken cancellationToken)
    {
        await payments.WaitForTurn(command.UserId, cancellationToken);
        var replayed = await payments.FindByIdempotencyKey(command.UserId, command.IdempotencyKey, cancellationToken);
        if (replayed is not null)
        {
            return replayed.Pack.PackId == command.PackId && replayed.Method == command.Method
                ? new RequestPaymentResponse(ResponseFor(replayed), replayed.Provider, Collection: null)
                : throw new IdempotencyKeyReused();
        }

        var me = await queries.Send(new GetMeQuery(command.UserId), cancellationToken);
        if (me.PhoneNumber is null)
        {
            throw new PhoneNumberRequired();
        }

        var pack = await catalog.FindPack(command.PackId, me.CountryCode, cancellationToken);
        if (pack is null)
        {
            throw await catalog.HasPack(command.PackId, me.CountryCode, cancellationToken)
                ? new CreditPackUnavailable()
                : new CreditPackNotFound();
        }

        if (pack.Credits != command.ShownCredits || pack.AmountMinor != command.ShownAmountMinor)
        {
            throw new CreditPackChanged();
        }

        var providerName = await catalog.ProviderFor(me.CountryCode, command.Method, cancellationToken) ?? throw new PaymentMethodUnavailable();
        var countries = await queries.Send(new ListActiveCountriesQuery(), cancellationToken);
        var country = countries.SingleOrDefault(c => c.Code == me.CountryCode) ?? throw new PaymentMethodUnavailable();
        var payer = PayerPhoneNumber.FromNational(command.PayerNationalNumber, country.DialCode, country.NationalNumberLength);

        var now = clock.GetUtcNow();
        if (await payments.HasPendingSince(command.UserId, now - Payment.PendingFor, cancellationToken))
        {
            throw new PaymentAlreadyPending();
        }

        var provider = providers.Find(providerName) ?? throw new PaymentUnavailable();
        PayerRequestLimit.EnsureAllows(await payers.LockAndLoad(payer, now - PayerRequestLimit.Window, cancellationToken), now);
        var payment = Payment.Request(ids.NewId(), ids.NewId(), command.UserId, pack, command.Method, provider.Name, command.IdempotencyKey, now);
        await payments.Save(payment, cancellationToken);
        await payers.Add(payer, payment, cancellationToken);
        return new RequestPaymentResponse(
            ResponseFor(payment),
            provider.Name,
            new PaymentCollectionRequest(payment.Id, pack.AmountMinor, pack.Currency, me.CountryCode, command.Method, payer.E164));
    }

    private static StartPaymentResponse ResponseFor(Payment payment) => new(
        payment.Id,
        PaymentMethodCodes.Of(payment.Method),
        payment.Pack.Credits,
        payment.Pack.AmountMinor,
        payment.Pack.Currency,
        payment.RequestedAt,
        payment.RequestedAt + Payment.PendingFor);
}