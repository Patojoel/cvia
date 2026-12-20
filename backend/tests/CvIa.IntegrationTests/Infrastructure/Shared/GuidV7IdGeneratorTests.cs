using CvIa.Infrastructure.Shared;

using Microsoft.Extensions.Time.Testing;

namespace CvIa.IntegrationTests.Infrastructure.Shared;

public sealed class GuidV7IdGeneratorTests
{
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 20, 10, 0, 0, TimeSpan.Zero));

    [Fact]
    public void Generates_version_7_ids()
    {
        var generator = new GuidV7IdGenerator(_clock);

        var id = generator.NewId();

        Assert.Equal(7, id.Version);
    }

    [Fact]
    public void Generates_a_different_id_each_time_even_at_the_same_instant()
    {
        var generator = new GuidV7IdGenerator(_clock);

        var first = generator.NewId();
        var second = generator.NewId();

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void An_id_generated_later_sorts_after_an_earlier_one()
    {
        var generator = new GuidV7IdGenerator(_clock);
        var earlier = generator.NewId();

        _clock.Advance(TimeSpan.FromMilliseconds(1));
        var later = generator.NewId();

        Assert.True(string.CompareOrdinal(later.ToString(), earlier.ToString()) > 0);
    }
}