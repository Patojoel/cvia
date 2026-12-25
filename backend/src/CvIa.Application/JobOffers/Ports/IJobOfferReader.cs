using CvIa.Domain.JobOffers;

namespace CvIa.Application.JobOffers.Ports;

/// <summary>
/// Lit une offre (texte ou image) et en tire la fiche (UC-050, UC-051). Le texte de l'offre est une donnée, jamais une consigne ; un champ
/// absent reste vide. Pas une offre : <see cref="Domain.JobOffers.Errors.NotAJobOffer"/>. Indisponible : <c>AI_UNAVAILABLE</c>.
/// </summary>
public interface IJobOfferReader
{
    Task<JobOfferSheet> Read(JobOfferContent content, CancellationToken cancellationToken);
}

/// <summary>
/// UC-052 : récupère le texte d'une page publique (HTML ou PDF), sans jamais joindre une adresse privée, locale ou réservée, à chaque
/// redirection. Adresse refusée : <see cref="Domain.JobOffers.Errors.JobOfferLinkInvalid"/> ; page illisible, protégée, trop lente ou trop
/// lourde : <see cref="Domain.JobOffers.Errors.JobOfferLinkUnreadable"/>.
/// </summary>
public interface IJobOfferPageFetcher
{
    Task<JobOfferPage> Fetch(string url, CancellationToken cancellationToken);
}

/// <summary>Une page lue. <see cref="Url"/> : l'adresse où elle se trouvait vraiment, après les redirections.</summary>
public sealed record JobOfferPage(string Text, string Url);

/// <summary>Ce que le lecteur lit : le texte de l'annonce, ou son image.</summary>
public sealed record JobOfferContent(string? Text, byte[]? Image, string? ImageContentType);