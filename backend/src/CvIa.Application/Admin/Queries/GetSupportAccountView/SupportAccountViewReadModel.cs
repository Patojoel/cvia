namespace CvIa.Application.Admin.Queries.GetSupportAccountView;

/// <summary>Ce que l'admin voit d'un compte : aucun contenu de CV, de lettre ni d'offre, aucun numéro ni e-mail (UC-075 R2).</summary>
public sealed record SupportAccountViewReadModel(
    SupportAccountReadModel Account,
    SupportBalanceReadModel Balance,
    IReadOnlyList<SupportMovementReadModel> Movements,
    IReadOnlyList<SupportPaymentReadModel> Payments,
    IReadOnlyList<SupportAiJobReadModel> AiJobs);

/// <summary>Le compte et ses moyens de connexion.</summary>
/// <param name="RegisteredAt">Date d'inscription.</param>
/// <param name="CountryCode">Pays du compte.</param>
/// <param name="UiLanguage">Langue : fr ou en.</param>
/// <param name="HasVerifiedPhone">Vrai si un numéro vérifié est lié.</param>
/// <param name="HasGoogle">Vrai si un compte Google est lié.</param>
/// <param name="HasVerifiedEmail">Vrai si un e-mail vérifié est lié.</param>
/// <param name="DeletionRequestedAt">Date de la demande de suppression, ou null si le compte est actif.</param>
/// <param name="IsAdmin">Vrai si le compte a le rôle admin.</param>
public sealed record SupportAccountReadModel(
    DateTimeOffset? RegisteredAt,
    string CountryCode,
    string UiLanguage,
    bool HasVerifiedPhone,
    bool HasGoogle,
    bool HasVerifiedEmail,
    DateTimeOffset? DeletionRequestedAt,
    bool IsAdmin);

/// <summary>Le solde.</summary>
/// <param name="Available">Crédits disponibles.</param>
/// <param name="Offered">Dont crédits offerts.</param>
/// <param name="NextOfferedExpiry">Échéance des prochains crédits offerts, ou null.</param>
public sealed record SupportBalanceReadModel(int Available, int Offered, DateTimeOffset? NextOfferedExpiry);

/// <summary>Un mouvement du grand livre (les 500 derniers).</summary>
/// <param name="Kind">Nature (ex. <c>purchase</c>, <c>refund</c>, <c>adjustment</c>).</param>
/// <param name="Amount">Nombre de crédits, signé.</param>
/// <param name="CreatedAt">Date.</param>
/// <param name="ExpiresAt">Échéance des crédits offerts, ou null.</param>
/// <param name="AdjustmentReason">Motif d'une correction, sans son commentaire ; null sinon.</param>
public sealed record SupportMovementReadModel(string Kind, int Amount, DateTimeOffset CreatedAt, DateTimeOffset? ExpiresAt, string? AdjustmentReason);

/// <summary>Un paiement (les 200 derniers). Le numéro qui a payé n'est jamais gardé.</summary>
/// <param name="Id">À donner comme <c>sourceId</c> pour corriger un paiement non crédité (UC-076 R9).</param>
/// <param name="RequestedAt">Date de la demande.</param>
/// <param name="PackName">Le pack payé.</param>
/// <param name="Credits">Crédits du pack.</param>
/// <param name="AmountMinor">Montant, dans la plus petite unité de la devise.</param>
/// <param name="Currency">Devise ISO 4217.</param>
/// <param name="Method">Opérateur : mtn_momo ou orange_money.</param>
/// <param name="ProviderRef">Référence du fournisseur, ou null si l'encaissement n'est pas parti.</param>
/// <param name="Status">pending, expired, confirmed ou failed.</param>
public sealed record SupportPaymentReadModel(
    Guid Id,
    DateTimeOffset RequestedAt,
    string PackName,
    int Credits,
    long AmountMinor,
    string Currency,
    string Method,
    string? ProviderRef,
    string Status);

/// <summary>Une tâche IA (les 200 dernières).</summary>
/// <param name="Id">À donner comme <c>sourceId</c> pour rendre une tâche débitée (UC-076 R9).</param>
/// <param name="RequestedAt">Date de la demande.</param>
/// <param name="Kind">Genre (ex. <c>cv.tailor</c>).</param>
/// <param name="Status">pending, succeeded ou failed.</param>
/// <param name="ErrorCode">Raison de l'échec, ou null.</param>
/// <param name="ReservedCredits">Crédits réservés, moins ceux déjà rendus si la tâche est débitée : le plus qu'on puisse rendre. Null pour une tâche gratuite.</param>
/// <param name="ReservationOutcome">debited, refunded, ou null tant que la réservation est ouverte.</param>
public sealed record SupportAiJobReadModel(
    Guid Id,
    DateTimeOffset RequestedAt,
    string Kind,
    string Status,
    string? ErrorCode,
    int? ReservedCredits,
    string? ReservationOutcome);