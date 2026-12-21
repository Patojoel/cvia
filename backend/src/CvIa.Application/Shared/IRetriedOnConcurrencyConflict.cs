namespace CvIa.Application.Shared;

/// <summary>
/// Marque une commande qui doit aboutir malgré une écriture concurrente (la déconnexion) : sur un conflit de version,
/// le dispatcher la rejoue une fois, depuis la relecture de l'état.
/// </summary>
public interface IRetriedOnConcurrencyConflict;