using CvIa.Application.Cv.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Commands.RewriteText;

/// <summary>UC-032 : compris dans le prix du parcours (R5) ; la réponse de l'assistant est bornée comme un CV (R7 du PRD).</summary>
public sealed class RewriteTextHandler(ICvAssistant assistant) : ICommandHandler<RewriteTextCommand, RewriteTextResponse>
{
    public async Task<RewriteTextResponse> Handle(RewriteTextCommand command, CancellationToken cancellationToken)
    {
        var lines = (await assistant.Rewrite(command.Text, command.Kind, command.Language, cancellationToken))
            .Select(line => line.Trim())
            .Where(line => line.Length > 0)
            .ToList();
        if (lines.Count is 0 or > CvDocumentRules.MaxMissions || lines.Any(line => line.Length > CvDocumentRules.LongText))
        {
            throw new AiOutputRejected();
        }

        return new RewriteTextResponse(lines);
    }
}