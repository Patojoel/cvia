using CvIa.Domain.Identity.Errors;
using CvIa.Domain.JobApplications.Errors;
using CvIa.Domain.Shared.Errors;
using CvIa.Infrastructure.Identity.Persistence;
using CvIa.Infrastructure.JobApplications.Persistence;

namespace CvIa.Infrastructure.Shared.Persistence;

/// <summary>
/// Une violation d'unicité (<c>23505</c>) est un conflit générique (409), sauf pour les index dont la violation a un sens métier propre :
/// leur nom donne l'erreur à lever.
/// </summary>
internal static class UniqueViolations
{
    private static readonly Dictionary<string, Func<DomainError>> ByConstraint = new(StringComparer.Ordinal)
    {
        // UC-009 C3 : l'adresse a été vérifiée sur un autre compte entre-temps.
        [UserEmailRecordConfiguration.VerifiedEmailIndex] = () => new EmailTaken(),

        // UC-090 R2 : la même offre envoyée deux fois au même moment.
        [JobApplicationRecordConfiguration.OnePerOfferIndex] = () => new ApplicationAlreadyExists(),
    };

    public static DomainError ErrorFor(string? constraintName) =>
        constraintName is not null && ByConstraint.TryGetValue(constraintName, out var create) ? create() : new UniqueConstraintConflict();
}