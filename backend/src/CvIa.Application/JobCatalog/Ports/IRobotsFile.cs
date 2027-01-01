using CvIa.Domain.JobCatalog;

namespace CvIa.Application.JobCatalog.Ports;

/// <summary>Demande à un site son fichier robots.txt (UC-119 R6).</summary>
public interface IRobotsFile
{
    /// <summary><c>false</c> sans adresse de contact réglée : aucun site n'est alors lu.</summary>
    bool IsOn { get; }

    /// <summary>Le robots.txt du site de cette page. <c>JobSourceLinkInvalid</c> si l'adresse n'est pas publique.</summary>
    Task<RobotsFile> Read(Uri page, CancellationToken cancellationToken);
}