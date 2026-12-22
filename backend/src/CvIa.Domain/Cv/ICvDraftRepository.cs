namespace CvIa.Domain.Cv;

public interface ICvDraftRepository
{
    Task<CvDraft?> Find(Guid userId, CancellationToken cancellationToken);

    Task Save(CvDraft draft, CancellationToken cancellationToken);

    /// <summary>Efface le brouillon du compte s'il existe (le CV global vient d'être créé).</summary>
    Task Delete(Guid userId, CancellationToken cancellationToken);
}