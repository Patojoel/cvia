namespace CvIa.Application.JobSearches.Commands.ObtainOffers;

public enum ObtainOutcome
{
    /// <summary>Les offres sont là et débitées.</summary>
    Given,

    /// <summary>La recherche est partie chez le fournisseur.</summary>
    Searching,

    /// <summary>La demande était déjà faite, ou la même recherche se rouvre : aucun crédit.</summary>
    AlreadyDone,
}

/// <summary><see cref="SearchId"/> : la recherche à lire, qui peut être une plus ancienne.</summary>
public sealed record ObtainOffersResponse(Guid SearchId, ObtainOutcome Outcome);