using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobCatalog.Errors;

public sealed class JobSiteReadingOff()
    : ServiceUnavailableError("JOB_SITE_READING_OFF", "La lecture des sites est fermée : l'adresse de contact du service n'est pas réglée.");