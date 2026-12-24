namespace CvIa.Domain.JobApplications;

/// <summary>Écriture des candidatures. Une candidature d'un autre compte est introuvable.</summary>
public interface IJobApplicationRepository
{
    Task<JobApplication?> FindOfOwner(Guid userId, Guid id, CancellationToken cancellationToken);

    /// <summary>UC-090 R2.</summary>
    Task<bool> ExistsForOffer(Guid userId, Guid offerId, CancellationToken cancellationToken);

    /// <summary>
    /// UC-090 R7 : les e-mails partis depuis <paramref name="since"/>, y compris ceux des candidatures supprimées. Le compteur du compte reste
    /// verrouillé jusqu'à la fin de la transaction : deux envois simultanés se comptent l'un après l'autre.
    /// </summary>
    Task<int> LockAndCountEmailsSince(Guid userId, DateTimeOffset since, CancellationToken cancellationToken);

    Task Save(JobApplication application, CancellationToken cancellationToken);

    /// <summary>
    /// UC-091 R5 : efface la candidature, ses messages, ses étapes et ses destinataires. La date de chaque envoi reste, sans rien
    /// d'autre, pour le compteur de R7.
    /// </summary>
    Task Delete(JobApplication application, CancellationToken cancellationToken);
}