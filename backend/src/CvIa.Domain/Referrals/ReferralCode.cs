using CvIa.Domain.Shared;

namespace CvIa.Domain.Referrals;

/// <summary>UC-105 R1 : le code d'un compte (clé : son <c>UserId</c>), donné une fois et jamais changé.</summary>
public sealed class ReferralCode : AggregateRoot
{
    private ReferralCode(Guid userId, string code, DateTimeOffset createdAt)
        : base(userId)
    {
        Code = code;
        CreatedAt = createdAt;
    }

    public string Code { get; }

    public DateTimeOffset CreatedAt { get; }

    public static ReferralCode Give(Guid userId, string code, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(code);
        return code.Length == ReferralRules.CodeLength && code.All(c => ReferralRules.CodeAlphabet.Contains(c, StringComparison.Ordinal))
            ? new ReferralCode(userId, code, now)
            : throw new ArgumentException("Code de parrainage mal formé.", nameof(code));
    }
}

public interface IReferralCodeRepository
{
    Task<bool> HasCode(Guid userId, CancellationToken cancellationToken);

    /// <summary>Le compte à qui ce code appartient, ou <c>null</c>.</summary>
    Task<Guid?> OwnerOf(string code, CancellationToken cancellationToken);

    Task Add(ReferralCode code, CancellationToken cancellationToken);
}