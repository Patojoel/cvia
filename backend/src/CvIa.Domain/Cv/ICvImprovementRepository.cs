namespace CvIa.Domain.Cv;

public interface ICvImprovementRepository
{
    /// <summary>Une amélioration s'insère une fois et ne change plus.</summary>
    Task Add(CvImprovement improvement, CancellationToken cancellationToken);

    /// <summary>UC-037 : les améliorations contiennent le CV ; elles partent avec lui.</summary>
    Task DeleteOfOwner(Guid userId, CancellationToken cancellationToken);
}