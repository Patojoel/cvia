using CvIa.Application.JobCatalog.Ports;

namespace CvIa.Application.JobCatalog.Night;

/// <summary>
/// UC-120 R2 : une page refusée peut l'être pour son adresse, que son auteur choisit (« union select »). Avant de croire que le site
/// refuse, une page déjà lue lui est redemandée, prise au hasard : personne ne peut la prévoir.
/// </summary>
public sealed class NightRefusals(INightWork work, IPostingPage pages)
{
    /// <summary>Au-delà, le site n'est plus sollicité cette nuit, sans être écarté.</summary>
    public const int MaxPerNight = 10;

    public async Task<bool> SiteStillAnswers(Guid sourceId, DateOnly night, CancellationToken cancellationToken)
    {
        if (await work.KnownPage(sourceId, night, cancellationToken) is not { } url)
        {
            return false;
        }

        try
        {
            return (await pages.Read(url, cancellationToken)).Failure is null or "not_found";
        }
        // Une page piégée est une page reçue : le site répond.
        catch (Exception error) when (PostingAnalyzer.IsTrap(error, cancellationToken))
        {
            return true;
        }
    }
}