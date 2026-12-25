namespace CvIa.Application.Identity.Queries.NormalizePhoneNumber;

public sealed record PhoneNumberReadModel(string E164)
{
    public override string ToString() => nameof(PhoneNumberReadModel);
}