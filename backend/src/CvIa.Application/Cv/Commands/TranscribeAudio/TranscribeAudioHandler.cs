using CvIa.Application.Cv.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Commands.TranscribeAudio;

/// <summary>UC-033 : format vérifié sur le contenu ; compris dans le prix du parcours (R5).</summary>
public sealed class TranscribeAudioHandler(ICvAssistant assistant) : ICommandHandler<TranscribeAudioCommand, TranscribeAudioResponse>
{
    public async Task<TranscribeAudioResponse> Handle(TranscribeAudioCommand command, CancellationToken cancellationToken)
    {
        var contentType = CvFiles.AudioType(command.Audio);
        var text = (await assistant.Transcribe(command.Audio, contentType, command.Language, cancellationToken)).Trim();
        return text.Length > CvDocumentRules.LongText ? throw new AiOutputRejected() : new TranscribeAudioResponse(text);
    }
}