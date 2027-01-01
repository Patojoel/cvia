namespace CvIa.Application.JobCatalog.Ports;

/// <summary>Les égards de la nuit envers le site lu par les lecteurs de la même portée.</summary>
public interface ISiteCourtesy
{
    /// <summary>
    /// UC-120 R2 et R3 : le délai demandé par le site, même long, est attendu, dès la première page ; <paramref name="isStillAllowed"/>
    /// est demandé avant chaque demande au site, qui sinon n'est pas faite (<c>source_stopped</c>).
    /// </summary>
    void AtNight(Func<CancellationToken, Task<bool>> isStillAllowed);

    /// <summary>Le robots.txt déjà lu pour cet hôte interdit cette adresse. Aucune demande n'est faite au site.</summary>
    bool IsForbidden(string url);
}