using System.Text.Json;

using CvIa.Application.Ai.Ports;
using CvIa.Application.Cv.Ports;
using CvIa.Application.Portfolios.Commands.SaveProjectDescription;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.Portfolios;

namespace CvIa.Application.Portfolios.Jobs;

/// <summary>Ce que la tâche garde de la demande.</summary>
public sealed record ProjectDescriptionInput(Guid DescriptionId, string Title, string Role, string Notes, string Language)
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
}

/// <summary>UC-102 : écrit la description avec les seuls mots du candidat, puis l'enregistre comme proposition (débit).</summary>
public sealed class ProjectDescriptionExecutor(ICvAssistant assistant, ICommandDispatcher commands) : IAiJobExecutor
{
    public string Kind => AiJobKinds.PortfolioDescribe;

    public async Task Run(AiJob job, AiJobInput input, CancellationToken cancellationToken)
    {
        var request = JsonSerializer.Deserialize<ProjectDescriptionInput>(input.Content, ProjectDescriptionInput.Json) ?? throw new AiOutputRejected();
        var written = await assistant.DescribeProject(
            new ProjectNotes(request.Title, request.Role, request.Notes), request.Language, cancellationToken);
        var text = PortfolioRules.CheckDescription($"{request.Title}\n{request.Role}\n{request.Notes}", written);
        await commands.Send(new SaveProjectDescriptionCommand(job.UserId, request.DescriptionId, job.Id, text), cancellationToken);
    }
}