namespace CvIa.Domain.Shared;

public interface IIntegrationEvent : IDomainEvent
{
    /// <summary>Nom stable de l'événement, un contrat avec ses consommateurs (ex. "billing.payment_confirmed").</summary>
    string Type { get; }
}