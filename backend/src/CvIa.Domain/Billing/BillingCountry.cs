using System.Globalization;

using CvIa.Domain.Billing.Errors;
using CvIa.Domain.Billing.Payments;
using CvIa.Domain.Shared;
using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Billing;

/// <summary>
/// Les réglages de recharge d'un pays (clé : son code), qui doivent rester cohérents ensemble : un seul pack mis en avant, le dernier pack
/// en vente, les positions. Une seule version pour tout (UC-078, T3). Un réglage déjà dans l'état demandé ne change rien, même avec une
/// version périmée (RC4) ; tout autre changement exige la version lue (RC5).
/// </summary>
public sealed class BillingCountry : Aggregate
{
    public const int MaxCredits = 1_000;

    /// <summary>Dans la plus petite unité de la devise : au-delà, le front n'afficherait plus le montant exact.</summary>
    public const long MaxPriceMinor = 100_000_000;

    /// <summary>UC-077 : en dessous, un pack donnerait des crédits au lieu de les vendre.</summary>
    public const int MinPricePerCreditMinor = 10;
    public const int MaxWelcomeBonusCredits = 20;

    private readonly List<CreditPack> _packs;
    private readonly List<PaymentMethodSetting> _methods;

    private BillingCountry(
        string countryCode,
        string currency,
        int welcomeBonusCredits,
        Guid? featuredPackId,
        IEnumerable<CreditPack> packs,
        IEnumerable<PaymentMethodSetting> methods,
        int version)
        : base(version)
    {
        CountryCode = countryCode;
        Currency = currency;
        WelcomeBonusCredits = welcomeBonusCredits;
        FeaturedPackId = featuredPackId;
        _packs = [.. packs.OrderBy(p => p.Position).ThenBy(p => p.Id)];
        _methods = [.. methods.OrderBy(m => m.Position)];
    }

    public string CountryCode { get; }

    /// <summary>La devise du pays : aucune méthode ne la change (UC-081 R1).</summary>
    public string Currency { get; }

    public int WelcomeBonusCredits { get; private set; }

    public Guid? FeaturedPackId { get; private set; }

    public IReadOnlyList<CreditPack> Packs => _packs;

    public IReadOnlyList<PaymentMethodSetting> Methods => _methods;

    public static BillingCountry Restore(
        string countryCode,
        string currency,
        int welcomeBonusCredits,
        Guid? featuredPackId,
        IEnumerable<CreditPack> packs,
        IEnumerable<PaymentMethodSetting> methods,
        int version) => new(countryCode, currency, welcomeBonusCredits, featuredPackId, packs, methods, version);

    /// <summary>
    /// UC-077 : un nouveau pack, hors vente (R4), à la fin. La devise est celle du pays (R1). Le même pack envoyé à nouveau ne change rien
    /// et rend <c>false</c> (RC4) ; le même id avec un autre contenu est un conflit.
    /// </summary>
    public bool AddPack(
        Guid packId, string nameFr, string nameEn, int credits, long priceMinor, int expectedVersion, Guid actorId, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(packId, Guid.Empty);
        nameFr = nameFr.Trim();
        nameEn = nameEn.Trim();
        if (_packs.Find(p => p.Id == packId) is { } existing)
        {
            return existing.NameFr == nameFr && existing.NameEn == nameEn && existing.Credits == credits && existing.PriceMinor == priceMinor
                ? false
                : throw new UniqueConstraintConflict();
        }

        ThrowIfStale(expectedVersion);
        EnsureBounds(credits, priceMinor);
        var position = (short)(_packs.Count + 1);
        _packs.Add(new CreditPack(packId, nameFr, nameEn, credits, priceMinor, position, IsOnSale: false));
        Record(new CreditPackAdded(
            packId,
            actorId,
            [
                new("name_fr", null, nameFr),
                new("name_en", null, nameEn),
                new("credits", null, Text(credits)),
                new("price_minor", null, Text(priceMinor)),
                new("position", null, Text(position)),
            ],
            now));
        return true;
    }

    /// <summary>
    /// UC-078 : mêmes bornes qu'à la création ; le pays et la devise ne changent pas (R1). Une nouvelle position décale les autres packs
    /// (1 à n). Les paiements déjà créés gardent leur prix (R2) : ils ne relisent pas le pack.
    /// </summary>
    public bool RevisePack(
        Guid packId, string nameFr, string nameEn, int credits, long priceMinor, int position, int expectedVersion, Guid actorId,
        DateTimeOffset now)
    {
        var pack = Pack(packId);
        nameFr = nameFr.Trim();
        nameEn = nameEn.Trim();
        var index = Math.Clamp(position, 1, _packs.Count) - 1;
        var currentIndex = _packs.IndexOf(pack);
        if (pack.NameFr == nameFr && pack.NameEn == nameEn && pack.Credits == credits && pack.PriceMinor == priceMinor && index == currentIndex)
        {
            return false;
        }

        ThrowIfStale(expectedVersion);
        EnsureBounds(credits, priceMinor);
        _packs.RemoveAt(currentIndex);
        _packs.Insert(index, pack with { NameFr = nameFr, NameEn = nameEn, Credits = credits, PriceMinor = priceMinor });
        Renumber();

        var changes = new List<AuditedChange>();
        Add(changes, "name_fr", pack.NameFr, nameFr);
        Add(changes, "name_en", pack.NameEn, nameEn);
        Add(changes, "credits", Text(pack.Credits), Text(credits));
        Add(changes, "price_minor", Text(pack.PriceMinor), Text(priceMinor));
        Add(changes, "position", Text(currentIndex + 1), Text(index + 1));
        Record(new CreditPackRevised(packId, actorId, changes, now));
        return true;
    }

    /// <summary>UC-078 R3 : un seul pack mis en avant par pays ; <c>null</c> : aucun.</summary>
    public bool FeaturePack(Guid? packId, int expectedVersion, Guid actorId, DateTimeOffset now)
    {
        if (packId is { } id)
        {
            _ = Pack(id);
        }

        if (packId == FeaturedPackId)
        {
            return false;
        }

        ThrowIfStale(expectedVersion);
        var before = FeaturedPackId;
        FeaturedPackId = packId;
        Record(new CreditPackFeatured(
            (packId ?? before)!.Value,
            actorId,
            [new("featured_pack_id", before?.ToString(), packId?.ToString())],
            now));
        return true;
    }

    /// <summary>UC-079 R4 : en vente seulement avec des crédits et un prix valides.</summary>
    public bool PutPackOnSale(Guid packId, int expectedVersion, Guid actorId, DateTimeOffset now)
    {
        var pack = Pack(packId);
        if (pack.IsOnSale)
        {
            return false;
        }

        ThrowIfStale(expectedVersion);
        EnsureBounds(pack.Credits, pack.PriceMinor);
        Replace(pack, pack with { IsOnSale = true });
        Record(new CreditPackPutOnSale(packId, actorId, now));
        return true;
    }

    /// <summary>UC-079 : retiré, jamais supprimé (R1) ; le dernier en vente demande une confirmation (R3).</summary>
    public bool WithdrawPack(Guid packId, bool confirmCloseTopUp, int expectedVersion, Guid actorId, DateTimeOffset now)
    {
        var pack = Pack(packId);
        if (!pack.IsOnSale)
        {
            return false;
        }

        ThrowIfStale(expectedVersion);
        if (!confirmCloseTopUp && _packs.Count(p => p.IsOnSale) == 1)
        {
            throw new LastCreditPackOnSale();
        }

        Replace(pack, pack with { IsOnSale = false });
        Record(new CreditPackWithdrawn(packId, actorId, now));
        return true;
    }

    /// <summary>UC-080 : seuls les moyens connus du pays s'ouvrent ou se ferment (R1).</summary>
    public bool OpenPaymentMethod(PaymentMethod method, int expectedVersion, Guid actorId, DateTimeOffset now)
    {
        var index = MethodIndex(method);
        if (_methods[index].IsOpen)
        {
            return false;
        }

        ThrowIfStale(expectedVersion);
        _methods[index] = _methods[index] with { IsOpen = true };
        Record(new PaymentMethodOpened(CountryCode, PaymentMethodCodes.Of(method), actorId, now));
        return true;
    }

    /// <summary>
    /// UC-080 : fermer le dernier moyen ouvert demande une confirmation (R3). Les paiements déjà lancés ne relisent pas le moyen (R2).
    /// </summary>
    public bool ClosePaymentMethod(PaymentMethod method, bool confirmCloseTopUp, int expectedVersion, Guid actorId, DateTimeOffset now)
    {
        var index = MethodIndex(method);
        if (!_methods[index].IsOpen)
        {
            return false;
        }

        ThrowIfStale(expectedVersion);
        if (!confirmCloseTopUp && _methods.Count(m => m.IsOpen) == 1)
        {
            throw new LastPaymentMethodOpen();
        }

        _methods[index] = _methods[index] with { IsOpen = false };
        Record(new PaymentMethodClosed(CountryCode, PaymentMethodCodes.Of(method), actorId, now));
        return true;
    }

    /// <summary>UC-081 : de 0 à 20 (R1, R3), pour les numéros vérifiés ensuite seulement (R2).</summary>
    public bool SetWelcomeBonus(int credits, int expectedVersion, Guid actorId, DateTimeOffset now)
    {
        if (credits == WelcomeBonusCredits)
        {
            return false;
        }

        ThrowIfStale(expectedVersion);
        if (credits is < 0 or > MaxWelcomeBonusCredits)
        {
            throw new WelcomeBonusOutOfRange();
        }

        var before = WelcomeBonusCredits;
        WelcomeBonusCredits = credits;
        Record(new WelcomeBonusSet(CountryCode, before, credits, actorId, now));
        return true;
    }

    private static void EnsureBounds(int credits, long priceMinor)
    {
        if (credits is < 1 or > MaxCredits)
        {
            throw new CreditPackCreditsOutOfRange();
        }

        if (priceMinor > MaxPriceMinor || priceMinor < (long)credits * MinPricePerCreditMinor)
        {
            throw new CreditPackPriceInvalid();
        }
    }

    private static void Add(List<AuditedChange> changes, string field, string before, string after)
    {
        if (before != after)
        {
            changes.Add(new AuditedChange(field, before, after));
        }
    }

    private static string Text(long value) => value.ToString(CultureInfo.InvariantCulture);

    private CreditPack Pack(Guid packId) => _packs.Find(p => p.Id == packId) ?? throw new CreditPackNotFound();

    private int MethodIndex(PaymentMethod method)
    {
        var index = _methods.FindIndex(m => m.Method == method);
        return index >= 0 ? index : throw new PaymentMethodNotFound();
    }

    private void Replace(CreditPack pack, CreditPack changed) => _packs[_packs.IndexOf(pack)] = changed;

    private void Renumber()
    {
        for (var i = 0; i < _packs.Count; i++)
        {
            _packs[i] = _packs[i] with { Position = (short)(i + 1) };
        }
    }
}