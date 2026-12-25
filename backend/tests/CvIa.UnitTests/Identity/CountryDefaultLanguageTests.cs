using CvIa.Domain.Identity;
using CvIa.Domain.Shared;
using CvIa.Domain.Shared.Errors;
using CvIa.UnitTests.Builders;

namespace CvIa.UnitTests.Identity;

/// <summary>UC-081 : la langue par défaut d'un pays réglée par l'admin.</summary>
public sealed class CountryDefaultLanguageTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 10, 14, 0, 0, TimeSpan.Zero);
    private static readonly Guid Admin = Guid.Parse("0193d5a0-0000-7000-8000-00000000ad01");

    [Fact]
    public void UC081_R1_the_default_language_is_changed_and_journaled()
    {
        var country = ACountry.Cameroon().Build();

        Assert.True(country.ChangeDefaultLanguage(UiLanguage.En, 0, Admin, Now));

        Assert.Equal(UiLanguage.En, country.DefaultLanguage);
        var fact = Assert.IsAssignableFrom<IAdministrativeAction>(Assert.Single(country.PullEvents()));
        Assert.Equal(("country.default_language_set", "CM"), (fact.Action, fact.TargetId));
        Assert.Equal(new AuditedChange("default_language", "fr", "en"), Assert.Single(fact.Changes));
    }

    [Fact]
    public void RC4_RC5_the_same_language_changes_nothing_and_an_old_version_is_refused()
    {
        var country = ACountry.Cameroon().Build();

        Assert.False(country.ChangeDefaultLanguage(UiLanguage.Fr, 3, Admin, Now));
        Assert.Throws<ConcurrencyConflictError>(() => country.ChangeDefaultLanguage(UiLanguage.En, 3, Admin, Now));
        Assert.Empty(country.PullEvents());
    }
}