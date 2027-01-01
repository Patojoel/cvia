namespace CvIa.Domain.Admin;

/// <summary>UC-073 : la liste fermée des actions du journal, un contrat repris par la contrainte CHECK de la base.</summary>
public static class AdminAuditActions
{
    public static readonly IReadOnlyList<string> All =
    [
        "admin_role.granted",
        "admin_role.revoked",
        "support_view.opened",
        "credits.adjusted",
        "credit_pack.added",
        "credit_pack.revised",
        "credit_pack.featured",
        "credit_pack.put_on_sale",
        "credit_pack.withdrawn",
        "payment_method.opened",
        "payment_method.closed",
        "country.welcome_bonus_set",
        "country.default_language_set",
        "currency.usd_rate_set",
        "prompt.version_activated",
        "job_sources.imported",
        "job_source.changed",
        "job_source.step",
        "job_posting.removed",
    ];
}