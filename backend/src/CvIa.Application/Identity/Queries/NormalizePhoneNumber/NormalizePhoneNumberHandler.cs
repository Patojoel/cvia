using CvIa.Application.Shared;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;

namespace CvIa.Application.Identity.Queries.NormalizePhoneNumber;

public sealed class NormalizePhoneNumberHandler(ICountryRepository countries) : IQueryHandler<NormalizePhoneNumberQuery, PhoneNumberReadModel>
{
    public async Task<PhoneNumberReadModel> Handle(NormalizePhoneNumberQuery query, CancellationToken cancellationToken)
    {
        // Les espaces d'un numéro copié d'un message ne comptent pas.
        var number = query.Number.Replace(" ", "", StringComparison.Ordinal);
        if (number.StartsWith('+'))
        {
            return new PhoneNumberReadModel(PhoneNumber.FromE164(number).Value);
        }

        var country = query.CountryCode is null ? null : await countries.Find(query.CountryCode, cancellationToken);
        return new PhoneNumberReadModel((country ?? throw new PhoneNumberInvalid()).ParsePhoneNumber(number).Value);
    }
}