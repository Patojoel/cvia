using CvIa.Domain.Identity;
using CvIa.Infrastructure.Identity.Options;
using CvIa.Infrastructure.Identity.Providers;

using Microsoft.Extensions.Options;

namespace CvIa.IntegrationTests.Persistence;

public sealed class HmacIdentityHasherTests
{
    private const string KeyA = "QUJDREVGR0hJSktMTU5PUFFSU1RVVldYWVowMTIzNDU=";
    private const string KeyB = "ICEiIyQlJicoKSorLC0uLzAxMjM0NTY3ODk6Ozw9Pj8=";
    private static readonly PhoneNumber Phone = PhoneNumber.FromE164("+237612345678");

    [Fact]
    public void The_same_number_always_gives_the_same_32_byte_fingerprint()
    {
        var hasher = Hasher(KeyA);

        Assert.Equal(hasher.Fingerprint(Phone), hasher.Fingerprint(Phone));
        Assert.Equal(32, hasher.Fingerprint(Phone).ToBytes().Length);
    }

    [Fact]
    public void Two_numbers_have_two_fingerprints()
    {
        var hasher = Hasher(KeyA);

        Assert.NotEqual(hasher.Fingerprint(Phone), hasher.Fingerprint(PhoneNumber.FromE164("+237612345679")));
    }

    [Fact]
    public void The_fingerprint_depends_on_the_secret_key()
    {
        Assert.NotEqual(Hasher(KeyA).Fingerprint(Phone), Hasher(KeyB).Fingerprint(Phone));
    }

    [Fact]
    public void The_email_token_hash_is_32_bytes_stable_and_depends_on_the_token_and_the_key()
    {
        var hasher = Hasher(KeyA);

        Assert.Equal(32, hasher.HashEmailToken("token-1").Length);
        Assert.Equal(hasher.HashEmailToken("token-1"), hasher.HashEmailToken("token-1"));
        Assert.NotEqual(hasher.HashEmailToken("token-1"), hasher.HashEmailToken("token-2"));
        Assert.NotEqual(hasher.HashEmailToken("token-1"), Hasher(KeyB).HashEmailToken("token-1"));
    }

    [Fact]
    public void The_code_hash_depends_on_the_number_and_on_the_code()
    {
        var hasher = Hasher(KeyA);
        var fingerprint = hasher.Fingerprint(Phone);
        var other = hasher.Fingerprint(PhoneNumber.FromE164("+237612345679"));

        Assert.Equal(hasher.HashCode(fingerprint, "123456"), hasher.HashCode(fingerprint, "123456"));
        Assert.NotEqual(hasher.HashCode(fingerprint, "123456"), hasher.HashCode(fingerprint, "123457"));
        Assert.NotEqual(hasher.HashCode(fingerprint, "123456"), hasher.HashCode(other, "123456"));
    }

    [Fact]
    public void A_fingerprint_can_never_be_taken_for_a_code_hash()
    {
        var hasher = Hasher(KeyA);

        Assert.NotEqual(hasher.Fingerprint(Phone).ToBytes(), hasher.HashCode(hasher.Fingerprint(Phone), ""));
    }

    [Theory]
    [InlineData("")]
    [InlineData("pas-du-base64 !!")]
    [InlineData("c2VjcmV0Y291cnQ=")]
    public void A_missing_or_short_key_is_refused(string key)
    {
        Assert.Throws<InvalidOperationException>(() => Hasher(key));
    }

    [Fact]
    public void The_generated_one_time_code_has_six_digits_with_leading_zeros_kept()
    {
        var generator = new RandomOneTimeCodeGenerator();

        var codes = Enumerable.Range(0, 2000).Select(_ => generator.Generate()).ToList();

        Assert.All(codes, code => Assert.Matches("^[0-9]{6}$", code));
        Assert.Contains(codes, code => code.StartsWith('0'));
    }

    private static HmacIdentityHasher Hasher(string key) =>
        new(Options.Create(new IdentitySecretsOptions { HashingKey = key }));
}