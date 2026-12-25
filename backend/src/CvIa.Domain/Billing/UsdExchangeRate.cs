using CvIa.Domain.Billing.Errors;
using CvIa.Domain.Shared;

namespace CvIa.Domain.Billing;

/// <summary>Le taux d'une devise (clé : son code) : combien d'unités mineures pour 1 USD (Q13). Sert au ratio coût sur revenu.</summary>
public sealed class UsdExchangeRate : Aggregate
{
    public const long MaxMinorPerUsd = 1_000_000_000;

    private UsdExchangeRate(string currency) => Currency = currency;

    private UsdExchangeRate(string currency, long minorPerUsd, DateTimeOffset setAt, int version)
        : base(version)
    {
        Currency = currency;
        MinorPerUsd = minorPerUsd;
        SetAt = setAt;
    }

    public string Currency { get; }

    /// <summary>0 tant qu'aucun taux n'est réglé.</summary>
    public long MinorPerUsd { get; private set; }

    public DateTimeOffset SetAt { get; private set; }

    /// <summary>Une devise sans taux : sa version attendue est 0.</summary>
    public static UsdExchangeRate Unset(string currency) => new(currency);

    public static UsdExchangeRate Restore(string currency, long minorPerUsd, DateTimeOffset setAt, int version) =>
        new(currency, minorPerUsd, setAt, version);

    public bool Set(long minorPerUsd, int expectedVersion, Guid actorId, DateTimeOffset now)
    {
        if (minorPerUsd == MinorPerUsd)
        {
            return false;
        }

        ThrowIfStale(expectedVersion);
        if (minorPerUsd is < 1 or > MaxMinorPerUsd)
        {
            throw new UsdRateOutOfRange();
        }

        long? before = IsNew ? null : MinorPerUsd;
        MinorPerUsd = minorPerUsd;
        SetAt = now;
        Record(new UsdExchangeRateSet(Currency, before, minorPerUsd, actorId, now));
        return true;
    }
}