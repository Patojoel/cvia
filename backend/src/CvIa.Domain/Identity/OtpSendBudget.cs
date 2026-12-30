using CvIa.Domain.Identity.Errors;

namespace CvIa.Domain.Identity;

/// <summary>
/// UC-111 R4 : le budget d'envois d'un pays sur 24 heures glissantes, commun à toutes les demandes de code. Il se vérifie après les limites
/// du numéro. Les demandes ordinaires s'arrêtent à 70 % : le reste va aux téléphones qui ont déjà confirmé leur numéro et à la suppression
/// d'un compte, pour qu'un abus ne coupe pas la connexion de tout un pays. La priorité ne dépend jamais de l'existence d'un compte,
/// que la réponse révélerait.
/// </summary>
/// <remarks>
/// Le verrou posé est celui du numéro, pas du pays : des demandes simultanées pour des numéros différents peuvent dépasser le plafond
/// de quelques unités. Accepté, pour ne pas faire attendre tout un pays sur un envoi.
/// </remarks>
public sealed class OtpSendBudget(IOneTimeCodeRepository codes, IOtpBudgetAlerts alerts, OtpPolicy policy)
{
    private const int WarningTenths = 5;
    private const int OrdinaryTenths = 7;

    public async Task Ensure(string countryCode, bool isPriority, DateTimeOffset now, CancellationToken cancellationToken)
    {
        // Sous la moitié, rien à signaler ni à refuser.
        if (await Filled(Share(WarningTenths)) is null)
        {
            return;
        }

        var filled = await Filled(policy.DailyBudgetPerCountry);
        if (filled is null)
        {
            alerts.BudgetHalfUsed(countryCode);
        }
        else
        {
            alerts.BudgetReached(countryCode);
        }

        var blocking = isPriority ? filled : await Filled(Share(OrdinaryTenths));
        if (blocking is { } sentAt)
        {
            // Budget pas encore plein : sans cette ligne, des visiteurs seraient refusés sans qu'aucune erreur ne sorte.
            if (filled is null)
            {
                alerts.OrdinaryRequestsRefused(countryCode);
            }

            throw new OtpDailyBudgetReached((int)Math.Ceiling((sentAt + OtpPolicy.Day - now).TotalSeconds));
        }

        // La date de l'envoi qui remplit ce plafond, ou null tant qu'il reste de la place.
        Task<DateTimeOffset?> Filled(int limit) => codes.FindNthLatestSend(countryCode, now - OtpPolicy.Day, limit, cancellationToken);
    }

    private int Share(int tenths) => (int)Math.Max(1, (long)policy.DailyBudgetPerCountry * tenths / 10);
}