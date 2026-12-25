using CvIa.Api.Cv.Requests;
using CvIa.Application.Cv.Commands.AnswerOfferQuestions;
using CvIa.Application.Cv.Commands.DuplicateTailoredCv;
using CvIa.Application.Cv.Commands.EditCoverLetter;
using CvIa.Application.Cv.Commands.EditTailoredCv;
using CvIa.Application.Cv.Commands.RenameTailoredCv;
using CvIa.Application.Cv.Commands.RequestCoverLetter;
using CvIa.Application.Cv.Commands.RequestCvTranslation;
using CvIa.Application.Cv.Commands.RequestOfferComparison;
using CvIa.Application.Cv.Commands.RequestTailoredCv;
using CvIa.Application.Cv.Commands.RequestTailoredCvFromDraft;
using CvIa.Application.Cv.Commands.UpdateTailoredCvs;
using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Api.Cv.Mappers;

/// <summary>Requête HTTP et compte du jeton vers commande : renomme et assemble, sans règle.</summary>
internal static class TailoredCvMappers
{
    public static RequestTailoredCvCommand ToCommand(RequestTailoredCvRequest body, string idempotencyKey, ICurrentUser user) =>
        new(user.UserId, body.Id, body.OfferId, body.Language, idempotencyKey, body.LetterTone);

    public static RequestCvTranslationCommand ToCommand(RequestCvTranslationRequest body, string idempotencyKey, ICurrentUser user) =>
        new(user.UserId, body.Id, body.TailoredCvId, body.Language, idempotencyKey);

    public static RenameTailoredCvCommand ToCommand(Guid tailoredCvId, RenameTailoredCvRequest body, ICurrentUser user) =>
        new(user.UserId, tailoredCvId, body.Version, body.Title);

    public static DuplicateTailoredCvCommand ToCommand(Guid tailoredCvId, DuplicateTailoredCvRequest body, ICurrentUser user) =>
        new(user.UserId, tailoredCvId, body.Id);

    public static RequestTailoredCvFromDraftCommand ToCommand(RequestTailoredCvFromDraftRequest body, string idempotencyKey, ICurrentUser user) =>
        new(user.UserId, body.Id, body.OfferId, body.Language, idempotencyKey);

    public static EditTailoredCvCommand ToCommand(Guid tailoredCvId, EditTailoredCvRequest body, ICurrentUser user) =>
        new(user.UserId, tailoredCvId, body.Version, body.Document);

    public static UpdateTailoredCvsCommand ToCommand(UpdateTailoredCvsRequest body, ICurrentUser user) =>
        new(user.UserId, body.Ids);

    public static RequestCoverLetterCommand ToCommand(Guid tailoredCvId, RequestCoverLetterRequest body, string idempotencyKey, ICurrentUser user) =>
        new(user.UserId, tailoredCvId, body.Tone, idempotencyKey);

    public static EditCoverLetterCommand ToCommand(Guid tailoredCvId, EditCoverLetterRequest body, ICurrentUser user) =>
        new(user.UserId, tailoredCvId, body.Version, body.Body);

    public static RequestOfferComparisonCommand ToCommand(Guid offerId, RequestOfferComparisonRequest body, ICurrentUser user) =>
        new(user.UserId, offerId, body.Language);

    public static AnswerOfferQuestionsCommand ToCommand(Guid offerId, AnswerOfferQuestionsRequest body, ICurrentUser user) =>
        new(user.UserId, offerId, body.Answers.Select(a => a is null ? throw new OfferAnswersInvalid() : new GivenAnswer(a.Demand, a.Level, a.Place ?? "", a.Statement ?? "")).ToList());
}