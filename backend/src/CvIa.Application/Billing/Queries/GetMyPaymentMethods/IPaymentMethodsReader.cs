namespace CvIa.Application.Billing.Queries.GetMyPaymentMethods;

public interface IPaymentMethodsReader
{
    Task<PaymentMethodsReadModel> ForCountry(string countryCode, CancellationToken cancellationToken);
}