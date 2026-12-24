using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Admin.Errors;

/// <summary>UC-073 : une ligne hors du contrat du journal ; l'action qui la demande est annulée avec elle (RC3).</summary>
public sealed class AdminAuditEntryInvalid()
    : BusinessRuleViolation("ADMIN_AUDIT_ENTRY_INVALID", "Cette action ne peut pas être inscrite au journal d'administration.");