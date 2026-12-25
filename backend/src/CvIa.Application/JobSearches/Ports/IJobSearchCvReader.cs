using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;
using CvIa.Domain.Shared.Errors;

namespace CvIa.Application.JobSearches.Ports;

/// <summary>UC-096 R4 : le CV d'où part la recherche, le CV global ou un CV adapté prêt du candidat ; <c>null</c> s'il n'y en a pas.</summary>
public interface IJobSearchCvReader
{
    Task<CvDocument?> Find(Guid userId, Guid? tailoredCvId, CancellationToken cancellationToken);
}

internal static class JobSearchCvs
{
    /// <summary>R2 : sans ce CV, pas de recherche.</summary>
    public static NotFoundError Missing(Guid? tailoredCvId) => tailoredCvId is null ? new GlobalCvNotFound() : new TailoredCvNotFound();
}