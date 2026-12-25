using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Cv.Errors;

/// <summary>UC-094, UC-095 : trop de calculs gratuits en 24 heures (chacun est un appel IA). Le dernier score reste affiché.</summary>
public sealed class CvScoreDailyLimit()
    : BusinessRuleViolation("CV_SCORE_DAILY_LIMIT", "Votre score a été calculé beaucoup de fois aujourd'hui. Le prochain calcul sera possible demain.");