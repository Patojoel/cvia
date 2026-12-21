namespace CvIa.Domain.Shared.Errors;

/// <summary>Une contrainte d'unicité de la base a refusé l'écriture (id déjà pris, numéro déjà inscrit…).</summary>
public sealed class UniqueConstraintConflict()
    : ConflictError("ALREADY_EXISTS", "Cette ressource existe déjà.");