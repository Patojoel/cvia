using CvIa.Application.Shared;

namespace CvIa.Application.Identity.Queries.NormalizePhoneNumber;

/// <summary>UC-074 R1 : un numéro complet, international (« + ») ou national avec son pays, mis au format E.164.</summary>
public sealed record NormalizePhoneNumberQuery(string Number, string? CountryCode) : IQuery<PhoneNumberReadModel>
{
    // Un numéro de téléphone ne sort dans aucun journal.
    public override string ToString() => nameof(NormalizePhoneNumberQuery);
}