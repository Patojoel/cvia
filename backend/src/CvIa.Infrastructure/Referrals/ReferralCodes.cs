using System.Security.Cryptography;

using CvIa.Application.Referrals.Ports;
using CvIa.Domain.Referrals;

namespace CvIa.Infrastructure.Referrals;

internal sealed class ReferralCodes : IReferralCodes
{
    public string Next() => RandomNumberGenerator.GetString(ReferralRules.CodeAlphabet, ReferralRules.CodeLength);
}