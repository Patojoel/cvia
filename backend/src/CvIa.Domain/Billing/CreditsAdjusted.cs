using System.Globalization;

using CvIa.Domain.Shared;

namespace CvIa.Domain.Billing;

/// <summary>UC-076 : un admin a corrigé un solde. Le commentaire est le motif écrit au journal ; il n'y a ni nom ni numéro.</summary>
public sealed record CreditsAdjusted(
    Guid UserId,
    Guid AdminId,
    int Amount,
    CreditAdjustmentReason AdjustmentReason,
    int AvailableBefore,
    int AvailableAfter,
    string Comment,
    DateTimeOffset OccurredAt) : IAdministrativeAction
{
    public Guid? ActorId => AdminId;

    public string Action => "credits.adjusted";

    public string TargetId => UserId.ToString();

    public IReadOnlyList<AuditedChange> Changes =>
    [
        new("amount", null, Amount.ToString(CultureInfo.InvariantCulture)),
        new("reason", null, CreditAdjustmentReasons.Code(AdjustmentReason)),
        new("available", AvailableBefore.ToString(CultureInfo.InvariantCulture), AvailableAfter.ToString(CultureInfo.InvariantCulture)),
    ];

    public string? Reason => Comment;
}