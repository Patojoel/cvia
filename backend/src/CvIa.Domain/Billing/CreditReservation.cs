namespace CvIa.Domain.Billing;

/// <summary>Comment une réservation s'est terminée (UC-025) : débitée au succès de la tâche, rendue à son échec.</summary>
public enum CreditReservationOutcome
{
    Debited,
    Refunded,
}

/// <summary>La fin d'une réservation, écrite une seule fois.</summary>
public sealed record CreditReservationCompletion(CreditReservationOutcome Outcome, DateTimeOffset CompletedAt);

/// <summary>
/// UC-025 : des crédits mis de côté pour une tâche (<paramref name="SourceId"/>, ex. une tâche IA), retirés du solde dès la réservation.
/// <paramref name="OfferedCredits"/> est la part prise sur les crédits offerts, rendue comme telle en cas d'échec.
/// </summary>
public sealed record CreditReservation(
    Guid Id,
    Guid UserId,
    Guid SourceId,
    int Credits,
    int OfferedCredits,
    DateTimeOffset ReservedAt,
    CreditReservationCompletion? Completion);