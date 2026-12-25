namespace CvIa.Domain.JobApplications;

/// <summary>Écriture des candidatures. Une candidature d'un autre compte est introuvable.</summary>
public interface IJobApplicationRepository
{
    Task<JobApplication?> FindOfOwner(Guid userId, Guid id, CancellationToken cancellationToken);

    /// <summary>UC-090 R2.</summary>
    Task<bool> ExistsForOffer(Guid userId, Guid offerId, CancellationToken cancellationToken);

    Task Save(JobApplication application, CancellationToken cancellationToken);

    /// <summary>UC-091 R5 : efface la candidature, ses envois, ses messages, ses étapes et ses destinataires.</summary>
    Task Delete(JobApplication application, CancellationToken cancellationToken);
}