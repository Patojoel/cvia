namespace CvIa.Application.Cv.Commands.TranscribeAudio;

/// <summary>Le texte, à relire et corriger avant de valider (CVG-02).</summary>
public sealed record TranscribeAudioResponse(string Text);