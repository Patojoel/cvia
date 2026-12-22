using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Documents.Errors;

/// <summary>UC-048 R3 : le texte ou la couleur principale ne se lit pas assez sur le fond.</summary>
public sealed class CvColorUnreadable()
    : BusinessRuleViolation("CV_COLOR_UNREADABLE", "Cette couleur ne se lit pas assez sur le fond choisi.");