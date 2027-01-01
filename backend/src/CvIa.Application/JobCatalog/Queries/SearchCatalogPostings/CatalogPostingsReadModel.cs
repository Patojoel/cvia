namespace CvIa.Application.JobCatalog.Queries.SearchCatalogPostings;

/// <summary>Une annonce de la base. Ses textes viennent d'un site inconnu : à afficher comme du texte.</summary>
/// <param name="Id">Identifiant de l'annonce.</param>
/// <param name="Title">Poste.</param>
/// <param name="Company">Employeur, éventuellement vide.</param>
/// <param name="City">Lieu écrit dans l'annonce, éventuellement vide.</param>
/// <param name="CountryCode">Pays de la source.</param>
/// <param name="SourceId">La source d'où elle vient.</param>
/// <param name="SourceName">Le nom de cette source.</param>
/// <param name="PostedOn">Date de parution, si elle est écrite.</param>
/// <param name="AddedOn">La nuit où elle est entrée.</param>
/// <param name="HasContact">Un contact est écrit dans l'annonce ; il n'est jamais renvoyé ici.</param>
public sealed record CatalogPostingReadModel(
    Guid Id,
    string Title,
    string Company,
    string City,
    string CountryCode,
    Guid SourceId,
    string SourceName,
    DateOnly? PostedOn,
    DateOnly AddedOn,
    bool HasContact);

/// <summary>20 annonces au plus, les plus récentes d'abord.</summary>
public sealed record CatalogPostingsReadModel(IReadOnlyList<CatalogPostingReadModel> Postings);