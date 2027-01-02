namespace CvIa.Application.Referrals.Queries.GetMyReferral;

/// <summary>UC-105 : le code du compte et ce qu'il a apporté.</summary>
/// <param name="Code">Le code à partager ; <c>null</c> pendant les premières secondes d'un nouveau compte.</param>
/// <param name="CreditsEach">Les crédits offerts à chacun après la première recharge du filleul.</param>
/// <param name="EarnedCredits">Les crédits déjà reçus par le parrain.</param>
/// <param name="ReferredCount">Le nombre de filleuls.</param>
/// <param name="Referred">Les 500 derniers filleuls, du plus récent au plus ancien, sans nom ni numéro.</param>
public sealed record MyReferralReadModel(
    string? Code, int CreditsEach, int EarnedCredits, int ReferredCount, IReadOnlyList<ReferredReadModel> Referred);

/// <summary>Un filleul : sa date d'inscription et, s'il a rechargé, les crédits reçus par le parrain (0 au-delà du plafond).</summary>
public sealed record ReferredReadModel(DateTimeOffset JoinedAt, DateTimeOffset? RewardedAt, int? EarnedCredits);

public interface IMyReferralReader
{
    Task<string?> FindCode(Guid userId, CancellationToken cancellationToken);

    Task<ReferralTotals> Totals(Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<ReferredReadModel>> Latest(Guid userId, int max, CancellationToken cancellationToken);
}

public sealed record ReferralTotals(int ReferredCount, int EarnedCredits);