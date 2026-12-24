using CvIa.Application.Cv.Queries.GetMyCoverLetter;
using CvIa.Application.Documents.Queries.GetMyCoverLetterDocument;
using CvIa.Application.Documents.Queries.GetMyCvDocument;
using CvIa.Application.Documents.Queries.GetMyCvLayout;
using CvIa.Application.Identity.Queries.GetMe;
using CvIa.Application.JobApplications.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.JobApplications;
using CvIa.Domain.JobApplications.Errors;

namespace CvIa.Application.JobApplications;

/// <summary>
/// Prépare l'e-mail d'une candidature avant tout enregistrement : adresse vérifiée (R6), CV en PDF dans la mise en page du candidat, lettre
/// s'il la veut. Un refus arrive donc avant que rien ne soit écrit.
/// </summary>
public static class ApplicationMailComposer
{
    public static async Task<ApplicationMail> Compose(
        IQueryDispatcher queries, Guid userId, ApplicationSource source, ApplicationContent content, bool withLetter, CancellationToken cancellationToken)
    {
        var me = await queries.Send(new GetMeQuery(userId), cancellationToken);
        if (me is not { EmailVerified: true, Email: { } replyTo })
        {
            throw new ApplicationEmailNotVerified();
        }

        var to = ApplicationRules.CheckRecipient(ApplicationChannel.Email, content.Recipient);
        var message = ApplicationRules.CheckMessage(ApplicationChannel.Email, content.Subject, content.Body);
        var layout = await queries.Send(new GetMyCvLayoutQuery(userId), cancellationToken);
        var cv = await queries.Send(
            new GetMyCvDocumentQuery(userId, CvFileKind.Pdf, layout.Template, layout.Format, layout.ShowPhoto, source.CvLanguage, source.TailoredCvId),
            cancellationToken);
        var attachments = new List<ApplicationAttachment> { new(cv.FileName, cv.ContentType, cv.Content) };
        if (withLetter && source.TailoredCvId is { } tailoredCvId)
        {
            var letter = await queries.Send(new GetMyCoverLetterDocumentQuery(userId, tailoredCvId, CvFileKind.Pdf), cancellationToken);
            attachments.Add(new ApplicationAttachment(letter.FileName, letter.ContentType, letter.Content));
        }

        return new ApplicationMail(source.Facts.FullName, replyTo, to, message.Subject, message.Body, source.Facts.IsEnglish, attachments);
    }

    /// <summary>La lettre du CV adapté est écrite.</summary>
    public static async Task<bool> HasLetter(IQueryDispatcher queries, Guid userId, Guid? tailoredCvId, CancellationToken cancellationToken)
    {
        if (tailoredCvId is not { } id)
        {
            return false;
        }

        try
        {
            return (await queries.Send(new GetMyCoverLetterQuery(userId, id), cancellationToken)).Body is not null;
        }
        catch (Domain.Cv.Errors.CoverLetterNotFound)
        {
            return false;
        }
    }
}