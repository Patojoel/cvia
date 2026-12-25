namespace CvIa.Application.Admin.Queries.SearchAccounts;

/// <summary>Le résultat de la recherche : aucun compte ou un seul, sans numéro ni e-mail.</summary>
/// <param name="Accounts">Vide : aucun compte.</param>
public sealed record AccountSearchReadModel(IReadOnlyList<FoundAccountReadModel> Accounts);

/// <summary>Un compte trouvé.</summary>
/// <param name="UserId">Identifiant du compte.</param>
/// <param name="CountryCode">Pays.</param>
/// <param name="UiLanguage">Langue : fr ou en.</param>
/// <param name="RegisteredAt">Date d'inscription.</param>
/// <param name="DeletionRequestedAt">Date de la demande de suppression, ou null.</param>
public sealed record FoundAccountReadModel(
    Guid UserId, string CountryCode, string UiLanguage, DateTimeOffset? RegisteredAt, DateTimeOffset? DeletionRequestedAt);