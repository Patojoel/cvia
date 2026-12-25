using CvIa.Api.Identity.Google;
using CvIa.Application.Notifications.Ports;

using Microsoft.Extensions.Options;

namespace CvIa.Api.Notifications;

/// <summary>Le lien des messages part de l'adresse publique du front (section <c>Frontend</c>).</summary>
internal sealed class NoticeLinks(IOptions<FrontendOptions> frontend) : INoticeLinks
{
    public string Alerts => frontend.Value.AlertsUrl;
}