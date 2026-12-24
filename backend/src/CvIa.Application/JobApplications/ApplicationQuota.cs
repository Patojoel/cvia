using CvIa.Domain.JobApplications;

namespace CvIa.Application.JobApplications;

/// <summary>UC-090 R7 : seuls les e-mails comptent, ils partent de notre serveur.</summary>
public static class ApplicationQuota
{
    public static async Task Check(IJobApplicationRepository applications, Guid userId, ApplicationSend send, CancellationToken cancellationToken)
    {
        if (send.Channel == ApplicationChannel.Email)
        {
            var since = send.SentAt - ApplicationRules.DailyWindow;
            ApplicationRules.CheckDailyLimit(await applications.LockAndCountEmailsSince(userId, since, cancellationToken));
        }
    }
}