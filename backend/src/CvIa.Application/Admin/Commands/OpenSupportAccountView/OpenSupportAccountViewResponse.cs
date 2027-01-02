using CvIa.Application.Admin.Queries.GetSupportAccountView;

namespace CvIa.Application.Admin.Commands.OpenSupportAccountView;

/// <summary>La fiche de support d'un compte (UC-075).</summary>
/// <param name="Account">Le compte et ses moyens de connexion.</param>
/// <param name="Balance">Le solde.</param>
/// <param name="Movements">Les 500 derniers mouvements de crédits.</param>
/// <param name="Payments">Les 200 derniers paiements.</param>
/// <param name="AiJobs">Les 200 dernières tâches IA.</param>
public sealed record OpenSupportAccountViewResponse(
    SupportAccountReadModel Account,
    SupportBalanceReadModel Balance,
    IReadOnlyList<SupportMovementReadModel> Movements,
    IReadOnlyList<SupportPaymentReadModel> Payments,
    IReadOnlyList<SupportAiJobReadModel> AiJobs);