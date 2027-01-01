using CvIa.Infrastructure.Ai.Jobs;

using Microsoft.Extensions.Hosting.Internal;

namespace CvIa.IntegrationTests.Infrastructure;

public sealed class ScriptedAssistantSettingsTests
{
    [Theory]
    [InlineData("Development", true, true)]
    [InlineData("Test", true, true)]
    [InlineData("Staging", true, false)]
    [InlineData("Production", true, false)]
    [InlineData("Production", false, true)]
    public void The_scripted_assistant_starts_in_development_and_test_only(string environment, bool isEnabled, bool isAccepted)
    {
        var result = new AiJobOptionsValidator(new HostingEnvironment { EnvironmentName = environment })
            .Validate(null, new AiJobOptions { EnableScriptedAssistant = isEnabled });

        Assert.Equal(isAccepted, result.Succeeded);
    }
}