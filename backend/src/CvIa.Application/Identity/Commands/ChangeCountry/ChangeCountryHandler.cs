using CvIa.Application.Billing.Queries.HasPendingPayment;
using CvIa.Application.Shared;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;

namespace CvIa.Application.Identity.Commands.ChangeCountry;

/// <summary>
/// UC-007b : un pays actif (R1), pas pendant un paiement en attente (R3), au plus tous les 30 jours (R4). Le numéro et le solde restent ;
/// packs, prix et moyens de paiement suivent le pays, relus à chaque lecture (R5).
/// </summary>
public sealed class ChangeCountryHandler(
    IUserRepository users,
    ICountryRepository countries,
    IQueryDispatcher queries,
    IIdGenerator ids,
    TimeProvider clock) : ICommandHandler<ChangeCountryCommand, ChangeCountryResponse>
{
    public async Task<ChangeCountryResponse> Handle(ChangeCountryCommand command, CancellationToken cancellationToken)
    {
        var user = await users.Get(command.UserId, cancellationToken);
        var country = await countries.Find(command.CountryCode, cancellationToken) ?? throw new CountryNotAvailable();
        if (country.Code != user.CountryCode && (await queries.Send(new HasPendingPaymentQuery(user.Id), cancellationToken)).HasPendingPayment)
        {
            throw new CountryChangeWhilePaymentPending();
        }

        var changed = user.ChangeCountry(country, ids.NewId(), clock.GetUtcNow());
        if (changed)
        {
            await users.Save(user, cancellationToken);
        }

        return new ChangeCountryResponse(user.Id, user.CountryCode, changed);
    }
}