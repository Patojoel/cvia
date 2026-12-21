namespace CvIa.Domain.Billing;

public interface ICreditAccountRepository
{
    /// <summary>Le compte de crédits de l'utilisateur, ou <c>null</c> s'il n'a encore aucun mouvement.</summary>
    Task<CreditAccount?> Find(Guid userId, CancellationToken cancellationToken);

    /// <summary>Insère les nouveaux mouvements et écrit le solde, avec la <c>version</c> lue (verrou optimiste).</summary>
    Task Save(CreditAccount account, CancellationToken cancellationToken);
}