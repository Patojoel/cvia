using CvIa.Application.Shared;

namespace CvIa.Application.Admin.Queries.GetCountryPaymentMethods;

/// <summary>UC-080 : tous les moyens de paiement connus d'un pays, ouverts ou fermés.</summary>
public sealed record GetCountryPaymentMethodsQuery(string CountryCode) : IQuery<CountryPaymentMethodsReadModel>;