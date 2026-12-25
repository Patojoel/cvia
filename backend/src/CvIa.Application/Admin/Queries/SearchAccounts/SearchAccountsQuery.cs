using CvIa.Application.Shared;

namespace CvIa.Application.Admin.Queries.SearchAccounts;

/// <summary>UC-074 : un compte par son identifiant, son numéro complet ou son e-mail vérifié. Un seul critère.</summary>
public sealed record SearchAccountsQuery(Guid? UserId, string? PhoneNumber, string? CountryCode, string? Email) : IQuery<AccountSearchReadModel>
{
    // Numéro et e-mail sont des données personnelles : ils ne sortent dans aucun journal.
    public override string ToString() => nameof(SearchAccountsQuery);
}