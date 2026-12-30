using CvIa.Domain.Identity.Errors;

namespace CvIa.Domain.Identity;

/// <summary>
/// Service de domaine : les règles qui demandent d'autres instances, dans l'ordre R4 (numéro bloqué),
/// R5 (délai de renvoi), R6 (plafond par couple numéro et appareil, puis plafond global du numéro, puis son plafond du jour : UC-111), R7 (plafond par appareil), puis la création du code (R8).
/// </summary>
public static class OneTimeCodeIssuance
{
    public static OneTimeCode Issue(OneTimeCodeHistory history, OtpPolicy policy, DateTimeOffset now, NewOneTimeCode request)
    {
        var latest = history.OfNumber.MaxBy(code => code.SentAt);

        if (latest is not null)
        {
            EnsureNotLocked(latest, policy, now);
            EnsureResendDelayPassed(latest, policy, now);
        }

        var windowStart = now - policy.Window;
        EnsureBelowLimit(
            history.OfNumber.Where(code => code.Device == request.Device).Select(code => code.SentAt),
            policy.MaxCodesPerNumberAndDevice, windowStart, policy.Window, now);
        EnsureBelowLimit(history.OfNumber.Select(code => code.SentAt), policy.MaxCodesPerNumber, windowStart, policy.Window, now);
        // UC-111 : le plafond du jour borne le harcèlement d'un numéro. Le téléphone qui l'a confirmé n'y est ni soumis ni compté,
        // sinon un tiers s'en servirait pour bloquer son titulaire. Il a son propre plafond, pour borner lui aussi ses envois.
        if (history.IsConfirmed(request.Device, now))
        {
            EnsureBelowLimit(
                history.OfNumber.Where(code => code.Device == request.Device).Select(code => code.SentAt),
                OtpPolicy.MaxCodesPerConfirmedPhonePerDay, now - OtpPolicy.Day, OtpPolicy.Day, now);
        }
        else
        {
            EnsureBelowLimit(
                history.OfNumber.Where(code => code.Device is not { } device || !history.IsConfirmed(device, now)).Select(code => code.SentAt),
                policy.MaxCodesPerNumberPerDay, now - OtpPolicy.Day, OtpPolicy.Day, now);
        }

        EnsureBelowLimit(history.SentToDevice, policy.MaxCodesPerDevice, windowStart, policy.Window, now);

        return OneTimeCode.Sent(request, now, policy.CodeLifetime);
    }

    private static void EnsureNotLocked(SentCode latest, OtpPolicy policy, DateTimeOffset now)
    {
        if (latest.RejectedAt.Count < policy.MaxAttempts)
        {
            return;
        }

        var lockedUntil = latest.RejectedAt.Order().ElementAt(policy.MaxAttempts - 1) + policy.Lockout;
        if (now < lockedUntil)
        {
            throw new PhoneNumberLocked(SecondsUntil(lockedUntil, now));
        }
    }

    private static void EnsureResendDelayPassed(SentCode latest, OtpPolicy policy, DateTimeOffset now)
    {
        var allowedAt = latest.SentAt + policy.ResendDelay;
        if (now < allowedAt)
        {
            throw new OtpResendTooEarly(SecondsUntil(allowedAt, now));
        }
    }

    // Un code compte dans la fenêtre tant que sentAt > now - fenêtre : à pile une heure, le plus ancien sort.
    private static void EnsureBelowLimit(
        IEnumerable<DateTimeOffset> sentAt, int limit, DateTimeOffset windowStart, TimeSpan window, DateTimeOffset now)
    {
        var inWindow = sentAt.Where(at => at > windowStart).Order().ToList();
        if (inWindow.Count >= limit)
        {
            throw new OtpTooManyRequests(SecondsUntil(inWindow[inWindow.Count - limit] + window, now));
        }
    }

    private static int SecondsUntil(DateTimeOffset moment, DateTimeOffset now) =>
        (int)Math.Ceiling((moment - now).TotalSeconds);
}