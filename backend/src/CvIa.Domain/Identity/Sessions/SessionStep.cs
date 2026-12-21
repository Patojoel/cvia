namespace CvIa.Domain.Identity;

/// <summary>Une étape de la session : <c>opened</c>, <c>renewed</c>, <c>logged_out</c> ou <c>revoked</c>.</summary>
public sealed record SessionStep(Guid StateId, string Step, DateTimeOffset At);