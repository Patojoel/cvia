using CvIa.Domain.Billing.Errors;

namespace CvIa.Domain.Billing.Payments;

/// <summary>
/// UC-023 R15 : un même numéro payeur reçoit au plus cinq demandes de paiement par heure, tous comptes confondus. Le numéro qui paie n'est pas
/// forcément celui du compte : sans cette limite, plusieurs comptes pourraient faire sonner le téléphone d'un tiers.
/// </summary>
public static class PayerRequestLimit
{
    public const int MaxRequests = 5;

    public static readonly TimeSpan Window = TimeSpan.FromHours(1);

    private static readonly TimeSpan WaitStep = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Refuse la demande de trop, avec l'attente avant que la plus ancienne des cinq dernières sorte de l'heure. L'heure de fin est arrondie
    /// aux cinq minutes suivantes de l'horloge : l'heure exacte dirait à n'importe qui quand ce numéro a été sollicité.
    /// </summary>
    public static void EnsureAllows(IReadOnlyCollection<DateTimeOffset> requests, DateTimeOffset now)
    {
        var recent = requests.Where(at => at > now - Window).OrderDescending().ToList();
        if (recent.Count >= MaxRequests)
        {
            var retryAt = recent[MaxRequests - 1] + Window;
            var steps = (retryAt.UtcTicks + WaitStep.Ticks - 1) / WaitStep.Ticks;
            var announced = new DateTimeOffset(steps * WaitStep.Ticks, TimeSpan.Zero);
            throw new PayerNumberLimitReached((int)Math.Ceiling((announced - now).TotalSeconds));
        }
    }
}