namespace CvIa.Application.Referrals.Ports;

/// <summary>Tire un code de parrainage au hasard (<see cref="Domain.Referrals.ReferralRules"/>).</summary>
public interface IReferralCodes
{
    string Next();
}