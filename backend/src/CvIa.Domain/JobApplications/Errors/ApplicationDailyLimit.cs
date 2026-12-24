using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobApplications.Errors;

/// <summary>UC-090 R7 : 10 e-mails sur les dernières 24 heures.</summary>
public sealed class ApplicationDailyLimit() : BusinessRuleViolation("APPLICATION_DAILY_LIMIT", "Vous avez envoyé 10 e-mails aujourd'hui. Revenez demain, ou passez par WhatsApp.");