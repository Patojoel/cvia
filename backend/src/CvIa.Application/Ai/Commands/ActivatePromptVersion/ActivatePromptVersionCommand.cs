using CvIa.Application.Shared;

namespace CvIa.Application.Ai.Commands.ActivatePromptVersion;

/// <summary>UC-084 : choisir la version utilisée d'une famille de consignes.</summary>
public sealed record ActivatePromptVersionCommand(Guid AdminId, string Prompt, string ActiveVersion, int Version)
    : ICommand<ActivatePromptVersionResponse>;