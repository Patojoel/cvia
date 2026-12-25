using CvIa.Application.Ai.Commands.ActivatePromptVersion;
using CvIa.Domain.Ai;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.Shared.Errors;
using CvIa.UnitTests.Fakes;

using Microsoft.Extensions.Time.Testing;

namespace CvIa.UnitTests.Ai;

public sealed class PromptVersionChoiceTests
{
    private static readonly Guid Admin = Guid.Parse("0193d5a0-0000-7000-8000-0000000000aa");
    private static readonly DateTimeOffset Now = new(2027, 1, 10, 9, 0, 0, TimeSpan.Zero);

    // Deux modules qui ajoutent chacun une version à la même famille.
    private static readonly PromptFamily[] Delivered =
    [
        new("cv-assistant", [PromptVersion.AsWritten("cv-assistant/v1")]),
        new("cv-assistant", [PromptVersion.AsWritten("cv-assistant/v2")]),
    ];

    private readonly InMemoryActivePromptVersions _versions = new()
    {
        Stored = ActivePromptVersion.Restore("cv-assistant", "cv-assistant/v2", Now.AddDays(-1), version: 3),
    };

    private Task<ActivatePromptVersionResponse> Activate(string version, int expected = 3, string prompt = "cv-assistant") =>
        new ActivatePromptVersionHandler(_versions, Delivered, new FakeTimeProvider(Now))
            .Handle(new ActivatePromptVersionCommand(Admin, prompt, version, expected), TestContext.Current.CancellationToken);

    [Fact]
    public async Task R2_only_a_delivered_version_can_be_chosen()
    {
        await Assert.ThrowsAsync<PromptVersionUnknown>(() => Activate("cv-assistant/v9"));
        Assert.Empty(_versions.Saved);
    }

    [Fact]
    public async Task A_prompt_that_does_not_exist_is_refused() =>
        await Assert.ThrowsAsync<PromptNotFound>(() => Activate("cv-assistant/v1", prompt: "letters"));

    [Fact]
    public async Task R1_R5_the_chosen_version_replaces_the_previous_one_and_is_journaled()
    {
        var response = await Activate("cv-assistant/v1");

        Assert.True(response.IsChanged);
        var active = Assert.Single(_versions.Saved);
        Assert.Equal(("cv-assistant/v1", Now), (active.Chosen, active.ActivatedAt));
        var fact = Assert.IsType<PromptVersionActivated>(Assert.Single(active.PullEvents()));
        Assert.Equal(
            ("cv-assistant", "cv-assistant/v2", "cv-assistant/v1", (Guid?)Admin), (fact.Family, fact.Before, fact.After, fact.ActorId));
    }

    // RC4 : renvoyer le même choix, même avec une version périmée, ne change rien.
    [Fact]
    public async Task RC4_choosing_the_version_already_chosen_changes_nothing()
    {
        Assert.False((await Activate("cv-assistant/v2", expected: 0)).IsChanged);
        Assert.Empty(_versions.Stored!.PullEvents());
    }

    [Fact]
    public async Task RC5_a_choice_made_on_an_outdated_version_is_refused() =>
        await Assert.ThrowsAsync<ConcurrencyConflictError>(() => Activate("cv-assistant/v1", expected: 2));

    // Une version retirée du code : la plus récente livrée est utilisée.
    [Theory]
    [InlineData("cv-assistant/v1", "cv-assistant/v1")]
    [InlineData("cv-assistant/v0", "cv-assistant/v2")]
    [InlineData(null, "cv-assistant/v2")]
    public void The_version_used_is_the_chosen_one_when_it_is_still_delivered(string? chosen, string used) =>
        Assert.Equal(used, new PromptFamily("cv-assistant", [.. Delivered.SelectMany(f => f.Versions)]).Effective(chosen).Name);
}