namespace CvIa.Domain.Shared.Errors;

/// <summary>Un système externe (SMS, paiement, IA) ne répond pas : l'appelant peut réessayer.</summary>
public abstract class ServiceUnavailableError(string code, string message) : DomainError(code, message);