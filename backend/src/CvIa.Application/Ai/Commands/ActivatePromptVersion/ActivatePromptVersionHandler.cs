using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Ai.Errors;

namespace CvIa.Application.Ai.Commands.ActivatePromptVersion;

public sealed class ActivatePromptVersionHandler(
    IActivePromptVersionRepository versions, IEnumerable<PromptFamily> families, TimeProvider clock)
    : ICommandHandler<ActivatePromptVersionCommand, ActivatePromptVersionResponse>
{
    public async Task<ActivatePromptVersionResponse> Handle(ActivatePromptVersionCommand command, CancellationToken cancellationToken)
    {
        var family = PromptFamilies.Find(families, command.Prompt) ?? throw new PromptNotFound();
        var active = await versions.Get(family.Name, cancellationToken);
        var isChanged = active.Activate(family, command.ActiveVersion, command.Version, command.AdminId, clock.GetUtcNow());
        await versions.Save(active, cancellationToken);
        return new ActivatePromptVersionResponse(isChanged);
    }
}