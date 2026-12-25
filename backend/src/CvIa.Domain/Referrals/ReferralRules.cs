namespace CvIa.Domain.Referrals;

/// <summary>UC-105 et UC-106 : les bornes du parrainage (PRD PAY-04).</summary>
public static class ReferralRules
{
    /// <summary>Crédits offerts au filleul et à son parrain, après la première recharge du filleul.</summary>
    public const int CreditsEach = 5;

    /// <summary>R5 : au-delà, sur <see cref="RewardWindow"/>, le filleul reçoit ses crédits mais plus le parrain (faux comptes en série).</summary>
    public const int MaxRewardsPerWindow = 20;

    public static readonly TimeSpan RewardWindow = TimeSpan.FromDays(30);

    public const int CodeLength = 8;

    /// <summary>Sans I, L, O, 0 ni 1 : le code se dicte et se recopie sans erreur.</summary>
    public const string CodeAlphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

    /// <summary>Le code tel qu'il est gardé : le filleul peut l'avoir tapé en minuscules.</summary>
    public static string Normalize(string code)
    {
        ArgumentNullException.ThrowIfNull(code);
        return code.Trim().ToUpperInvariant();
    }
}