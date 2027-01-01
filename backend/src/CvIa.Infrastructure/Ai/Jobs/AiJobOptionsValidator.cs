using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.Ai.Jobs;

/// <summary>L'assistant scripté invente ses réponses et remplace les sites : il n'existe qu'en Development et Test.</summary>
internal sealed class AiJobOptionsValidator(IHostEnvironment environment) : IValidateOptions<AiJobOptions>
{
    public ValidateOptionsResult Validate(string? name, AiJobOptions options) =>
        options.EnableScriptedAssistant && !environment.IsDevelopment() && !environment.IsEnvironment("Test")
            ? ValidateOptionsResult.Fail("Ai:EnableScriptedAssistant n'est accepté qu'en Development et Test.")
            : ValidateOptionsResult.Success;
}