using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Commands.TranscribeAudio;

/// <summary>UC-033 : transcrire une réponse vocale. Rien n'est écrit ; l'enregistrement n'est pas gardé.</summary>
public sealed record TranscribeAudioCommand(Guid UserId, byte[] Audio, string Language) : ICommand<TranscribeAudioResponse>, ICommandInSteps;