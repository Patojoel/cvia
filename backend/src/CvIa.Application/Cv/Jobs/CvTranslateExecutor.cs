using System.Text.Json;

using CvIa.Application.Ai.Ports;
using CvIa.Application.Cv.Commands.SaveTailoredCv;
using CvIa.Application.Cv.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Jobs;

/// <summary>Ce que la tâche de traduction garde de la demande ; <see cref="SourceCvId"/> <c>null</c> : le CV global.</summary>
public sealed record CvTranslateInput(Guid TranslationId, Guid? SourceCvId, string Language)
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
}

/// <summary>
/// UC-097 : traduit les textes du CV du moment, redemande une fois ceux dont un nombre a changé (R2), puis enregistre la traduction (débit).
/// Une sortie encore infidèle : nouvelle tentative de la tâche, puis remboursement. L'original n'est jamais modifié.
/// </summary>
public sealed class CvTranslateExecutor(
    ITailoredCvRepository tailoredCvs, IGlobalCvRepository globalCvs, ICvAssistant assistant, ICommandDispatcher commands) : IAiJobExecutor
{
    public string Kind => AiJobKinds.CvTranslate;

    public async Task Run(AiJob job, AiJobInput input, CancellationToken cancellationToken)
    {
        var request = JsonSerializer.Deserialize<CvTranslateInput>(input.Content, CvTranslateInput.Json) ?? throw new AiOutputRejected();
        var (document, original) = await SourceOf(job.UserId, request.SourceCvId, cancellationToken);
        var texts = CvTranslationRules.TextsOf(document);
        var translated = await assistant.Translate(texts, request.Language, cancellationToken);
        if (CvTranslationRules.Unfaithful(document, translated, allowsLostNumbers: false) is { Count: > 0 } wrong)
        {
            var again = await assistant.Translate(wrong, request.Language, cancellationToken);
            translated = [.. again, .. translated.Where(text => !again.Any(better => better.Index == text.Index))];
        }

        // UC-067 : sans changement à montrer, mais les compétences déjà connues ne seront pas ajoutées une seconde fois.
        var content = new TailoredCvContent(CvTranslationRules.Apply(document, translated, request.Language), request.Language, null, null)
        {
            Source = original is null ? null : new TailoredCvSource(original, []),
        };
        await commands.Send(new SaveTailoredCvCommand(job.UserId, request.TranslationId, job.Id, content, Score: null), cancellationToken);
    }

    private async Task<(CvDocument Document, CvDocument? Original)> SourceOf(Guid userId, Guid? sourceCvId, CancellationToken cancellationToken)
    {
        if (sourceCvId is not { } id)
        {
            var global = await globalCvs.FindOfOwner(userId, cancellationToken) ?? throw new GlobalCvNotFound();
            return (global.Document, global.Document);
        }

        var source = await tailoredCvs.FindOfOwner(userId, id, cancellationToken) ?? throw new TailoredCvNotFound();
        var content = source.Content ?? throw new TailoredCvNotReady();
        return (content.Document, content.Source?.Original);
    }
}