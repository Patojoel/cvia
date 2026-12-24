using CvIa.Domain.JobApplications.Errors;
using CvIa.Domain.Shared;

namespace CvIa.Domain.JobApplications;

/// <summary>
/// UC-090 à UC-092 : la candidature d'un compte à une offre. Elle naît avec son premier envoi ; les envois suivants sont des relances.
/// Son étape se déduit de la dernière étape notée (sans étape : envoyée, en attente). Ses ids viennent du front.
/// </summary>
public sealed class JobApplication : AggregateRoot
{
    private readonly List<ApplicationSend> _sends;
    private readonly List<ApplicationStep> _steps;
    private readonly List<Guid> _uncertainSends = [];

    private JobApplication(Guid id, Guid userId, Guid offerId, Guid? tailoredCvId, ApplicationSend first)
        : base(id)
    {
        UserId = userId;
        OfferId = offerId;
        TailoredCvId = tailoredCvId;
        CreatedAt = first.SentAt;
        _sends = [first];
        _steps = [];
    }

    private JobApplication(
        Guid id, Guid userId, Guid offerId, Guid? tailoredCvId, string note, DateTimeOffset createdAt,
        IEnumerable<ApplicationSend> sends, IEnumerable<ApplicationStep> steps, int version)
        : base(id, version)
    {
        UserId = userId;
        OfferId = offerId;
        TailoredCvId = tailoredCvId;
        Note = note;
        CreatedAt = createdAt;
        _sends = [.. sends];
        _steps = [.. steps];
    }

    public Guid UserId { get; }

    public Guid OfferId { get; }

    /// <summary>Le CV adapté envoyé ; <c>null</c> : le CV global.</summary>
    public Guid? TailoredCvId { get; }

    public string Note { get; private set; } = "";

    public DateTimeOffset CreatedAt { get; }

    public IReadOnlyList<ApplicationSend> Sends => _sends;

    public IReadOnlyList<ApplicationStep> Steps => _steps;

    /// <summary>Les envois retirés à l'instant dont on ne sait pas s'ils sont partis.</summary>
    public IReadOnlyList<Guid> UncertainSends => _uncertainSends;

    public string Stage => ApplicationRules.StageOf(_steps.MaxBy(step => step.RecordedAt)?.Kind);

    /// <summary>UC-090 : la candidature et son premier envoi.</summary>
    public static JobApplication Open(Guid id, Guid userId, Guid offerId, Guid? tailoredCvId, ApplicationSend first)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(userId, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfEqual(offerId, Guid.Empty);
        return new JobApplication(id, userId, offerId, tailoredCvId, first);
    }

    public static JobApplication Restore(
        Guid id, Guid userId, Guid offerId, Guid? tailoredCvId, string note, DateTimeOffset createdAt,
        IEnumerable<ApplicationSend> sends, IEnumerable<ApplicationStep> steps, int version) =>
        new(id, userId, offerId, tailoredCvId, note, createdAt, sends, steps, version);

    public bool HasSend(Guid sendId) => _sends.Any(send => send.Id == sendId);

    /// <summary>UC-092 R3 : 24 heures entre deux envois, 3 relances au plus, aucune après une réponse.</summary>
    public void FollowUp(ApplicationSend send)
    {
        if (Stage is ApplicationStages.Refused or ApplicationStages.Accepted)
        {
            throw new ApplicationClosed();
        }

        if (_sends.Count > ApplicationRules.MaxFollowUps)
        {
            throw new FollowUpLimit();
        }

        if (_sends.Count > 0 && send.SentAt - _sends.Max(s => s.SentAt) < ApplicationRules.MinBetweenSends)
        {
            throw new FollowUpTooSoon();
        }

        _sends.Add(send);
    }

    /// <summary>
    /// UC-090 R8 : l'e-mail n'est pas parti, son envoi est retiré. Sans aucun envoi, la candidature n'existe plus. S'il a pu partir
    /// (<paramref name="mayHaveLeft"/>), il continue de compter dans la limite du jour.
    /// </summary>
    public void Withdraw(Guid sendId, bool mayHaveLeft)
    {
        if (_sends.RemoveAll(send => send.Id == sendId) > 0 && mayHaveLeft)
        {
            _uncertainSends.Add(sendId);
        }
    }

    /// <summary>UC-091 R2 : la dernière étape notée fait foi. Une étape déjà notée (renvoi du front) n'est pas ajoutée deux fois.</summary>
    public void Record(ApplicationStep step)
    {
        if (_steps.All(existing => existing.Id != step.Id))
        {
            _steps.Add(step);
        }
    }

    /// <summary>UC-091 R4.</summary>
    public void WriteNote(string note)
    {
        var clean = ApplicationRules.Lines(note);
        Note = clean.Length <= ApplicationRules.MaxNote ? clean : throw new ApplicationNoteTooLong();
    }
}

/// <summary>Un envoi (le premier, puis les relances). <see cref="Message"/> n'est présent que pour un envoi nouveau.</summary>
public sealed record ApplicationSend(Guid Id, ApplicationChannel Channel, string Recipient, DateTimeOffset SentAt, ApplicationMessage? Message = null)
{
    /// <summary>R5 : un destinataire valable pour ce canal, un message dans ses bornes.</summary>
    public static ApplicationSend Create(Guid id, ApplicationChannel channel, string recipient, string subject, string body, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(id, Guid.Empty);
        return new ApplicationSend(
            id, channel, ApplicationRules.CheckRecipient(channel, recipient), now, ApplicationRules.CheckMessage(channel, subject, body));
    }
}

public sealed record ApplicationMessage(string Subject, string Body);

/// <summary>Une étape notée par le candidat ; <see cref="OccursAt"/> : la date de l'entretien.</summary>
public sealed record ApplicationStep(Guid Id, string Kind, DateTimeOffset? OccursAt, DateTimeOffset RecordedAt)
{
    /// <summary>UC-091 R2 : un entretien a sa date (un an autour d'aujourd'hui) ; les autres étapes n'en ont pas.</summary>
    public static ApplicationStep Create(Guid id, string kind, DateTimeOffset? occursAt, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(id, Guid.Empty);
        var valid = kind == ApplicationStages.Interview
            ? occursAt is { } date && (date - now).Duration() <= ApplicationRules.InterviewWindow
            : ApplicationRules.StepKinds.Contains(kind) && occursAt is null;
        return valid ? new ApplicationStep(id, kind, occursAt?.ToUniversalTime(), now) : throw new ApplicationStepInvalid();
    }
}

/// <summary>Par où part la candidature : un contrat stocké en base.</summary>
public enum ApplicationChannel
{
    Email,
    WhatsApp,
    Site,
}

/// <summary>Les étapes d'une candidature envoyée. <see cref="Waiting"/> est une étape notée (retour en attente) ; elle se lit <see cref="Sent"/>.</summary>
public static class ApplicationStages
{
    public const string Sent = "sent";
    public const string Waiting = "waiting";
    public const string Interview = "interview";
    public const string Refused = "refused";
    public const string Accepted = "accepted";
}