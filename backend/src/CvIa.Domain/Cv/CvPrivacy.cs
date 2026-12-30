namespace CvIa.Domain.Cv;

/// <summary>UC-100 R3 : ce qu'un CV montre à un inconnu qui a son lien.</summary>
public static class CvPrivacy
{
    /// <summary>
    /// Une copie sans date de naissance, nationalité ni situation familiale, sans les référents (les coordonnées d'autres personnes), sans les liens éteints (UC-108), et sans
    /// le téléphone si le candidat ne le montre pas. L'e-mail reste : c'est par lui qu'on répond.
    /// </summary>
    public static CvDocument ForPublic(CvDocument document, bool showsPhone)
    {
        ArgumentNullException.ThrowIfNull(document);
        var identity = document.Identity;
        return document with
        {
            Identity = new CvIdentity(identity.FullName, identity.Headline, identity.City, showsPhone ? identity.Phone : "", identity.Email),
            Referees = [],
            Links = document.Links.Where(link => link.OnCv).ToList(),
        };
    }
}