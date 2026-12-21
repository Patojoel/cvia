using CvIa.Application.Billing.Ports;
using CvIa.Application.Identity.Queries.GetMe;
using CvIa.Application.Identity.Queries.ListActiveCountries;
using CvIa.Application.Shared;
using CvIa.Domain.Billing.Errors;
using CvIa.Domain.Billing.Payments;

namespace CvIa.Application.Billing.Commands.StartPayment;

/// <summary>
/// UC-023 : un rejeu de la clé rend le même paiement (R7) ; sinon numéro vérifié (R1), pack du pays relu en base (R2, R3), moyen ouvert (R4),
/// numéro payeur au format du pays (R5), aucun paiement en attente (R6), puis l'encaissement chez le fournisseur. Une panne du
/// fournisseur annule tout (R14).
/// </summary>
public sealed class StartPaymentHandler(
    IQueryDispatcher queries,
    IPaymentCatalog catalog,
    IPaymentRepository payments,
    IPaymentProviders providers,
    IIdGenerator ids,
    TimeProvider clock) : ICommandHandler<StartPaymentCommand, StartPaymentResponse>
{
    public async Task<StartPaymentResponse> Handle(StartPaymentCommand command, CancellationToken cancellationToken)
    {
        var replayed = await payments.FindByIdempotencyKey(command.UserId, command.IdempotencyKey, cancellationToken);
        if (replayed is not null)
        {
            return replayed.Pack.PackId == command.PackId && replayed.Method == command.Method
                ? ResponseFor(replayed)
                : throw new IdempotencyKeyReused();
        }

        var me = await queries.Send(new GetMeQuery(command.UserId), cancellationToken);
        if (me.PhoneNumber is null)
        {
            throw new PhoneNumberRequired();
        }

        var pack = await catalog.FindPack(command.PackId, me.CountryCode, cancellationToken) ?? throw new CreditPackNotFound();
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
        var payment = Payment.Request(ids.NewId(), ids.NewId(), command.UserId, pack, command.Method, provider.Name, command.IdempotencyKey, now);
        var providerRef = await provider.RequestCollection(
            new PaymentCollectionRequest(payment.Id, pack.AmountMinor, pack.Currency, command.Method, payer.E164),
            cancellationToken);
        payment.Started(providerRef);
        await payments.Save(payment, cancellationToken);
        return ResponseFor(payment);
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