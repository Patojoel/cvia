namespace CvIa.Domain.Shared.Errors;

public abstract class UnauthenticatedError(string code, string message) : DomainError(code, message);