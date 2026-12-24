using CvIa.Domain.Shared;
using CvIa.Domain.Shared.Errors;

namespace CvIa.UnitTests.Shared;

/// <summary>Le socle commun, vu par un agrégat à clé texte.</summary>
public sealed class AggregateTests
{
    [Fact]
    public void Refuses_a_change_based_on_a_version_read_before_another_write()
    {
        var setting = new TextKeyedSetting("CM", version: 3);

        var refusal = Assert.Throws<ConcurrencyConflictError>(() => setting.ThrowIfStale(2));

        Assert.Equal("CONCURRENCY_CONFLICT", refusal.Code);
    }

    [Fact]
    public void Accepts_a_change_based_on_the_current_version()
    {
        var setting = new TextKeyedSetting("CM", version: 3);

        setting.ThrowIfStale(3);

        Assert.Equal(3, setting.Version);
        Assert.False(setting.IsNew);
    }

    private sealed class TextKeyedSetting(string code, int version) : Aggregate(version)
    {
        public string Code { get; } = code;
    }
}