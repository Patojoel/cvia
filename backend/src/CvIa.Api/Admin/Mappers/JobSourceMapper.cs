using CvIa.Api.Admin.Requests;
using CvIa.Application.JobCatalog.Commands.ActivateJobSource;
using CvIa.Application.JobCatalog.Commands.ChangeJobSourceAccess;
using CvIa.Application.JobCatalog.Commands.CheckJobSourceRobots;
using CvIa.Application.JobCatalog.Commands.DiscardJobSource;
using CvIa.Application.JobCatalog.Commands.ReopenJobSource;
using CvIa.Application.JobCatalog.Commands.RequestJobSourceTrial;
using CvIa.Application.JobCatalog.Commands.ReviewJobSourceTerms;
using CvIa.Application.JobCatalog.Commands.StopJobSource;
using CvIa.Application.Shared;

namespace CvIa.Api.Admin.Mappers;

internal static class JobSourceMapper
{
    public static ChangeJobSourceAccessCommand ToCommand(Guid sourceId, ChangeJobSourceAccessRequest body, ICurrentUser user) =>
        new(user.UserId, sourceId, body.Version, body.ListUrl, body.Mode, body.Platform, body.LinkFilter, body.RequestBody);

    public static ReviewJobSourceTermsCommand ToCommand(Guid sourceId, ReviewJobSourceTermsRequest body, ICurrentUser user) =>
        new(user.UserId, sourceId, body.Version, body.Verdict, body.Note, body.ReviewerName, body.ReviewedOn);

    public static CheckJobSourceRobotsCommand ToCheckRobots(Guid sourceId, ICurrentUser user) => new(user.UserId, sourceId);

    public static DiscardJobSourceCommand ToCommand(Guid sourceId, DiscardJobSourceRequest body, ICurrentUser user) =>
        new(user.UserId, sourceId, body.Reason);

    public static ReopenJobSourceCommand ToCommand(Guid sourceId, ReopenJobSourceRequest body, ICurrentUser user) =>
        new(user.UserId, sourceId, body.WrittenAgreement);

    public static RequestJobSourceTrialCommand ToTrial(Guid sourceId, string idempotencyKey, ICurrentUser user) =>
        new(user.UserId, sourceId, idempotencyKey);

    public static ActivateJobSourceCommand ToActivate(Guid sourceId, ICurrentUser user) => new(user.UserId, sourceId);

    public static StopJobSourceCommand ToCommand(Guid sourceId, StopJobSourceRequest body, ICurrentUser user) =>
        new(user.UserId, sourceId, body.Reason);
}