using CvIa.Domain.Notifications;
using CvIa.Domain.Notifications.Errors;

namespace CvIa.UnitTests.Notifications;

/// <summary>Notre serveur appelle cette adresse : elle ne peut mener qu'au service de notifications d'un navigateur connu.</summary>
public sealed class PushSubscriptionTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 25, 9, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("https://fcm.googleapis.com/fcm/send/abc:def")]
    [InlineData("https://updates.push.services.mozilla.com/wpush/v2/abc")]
    [InlineData("https://web.push.apple.com/abc")]
    [InlineData("https://db5p.notify.windows.com/w/?token=abc")]
    public void The_push_service_of_a_browser_is_accepted(string endpoint) => Assert.Equal(endpoint, Create(endpoint).Endpoint);

    [Theory]
    [InlineData("http://fcm.googleapis.com/fcm/send/abc")]
    [InlineData("https://fcm.googleapis.com:8443/fcm/send/abc")]
    [InlineData("https://user@fcm.googleapis.com/fcm/send/abc")]
    [InlineData("https://fcm.googleapis.com.piege.test/abc")]
    [InlineData("https://notify.windows.com.piege.test/abc")]
    [InlineData("https://169.254.169.254/latest/meta-data")]
    [InlineData("https://localhost/abc")]
    [InlineData("/abc")]
    [InlineData("")]
    public void Any_other_address_is_refused(string endpoint) => Assert.Throws<PushSubscriptionInvalid>(() => Create(endpoint));

    [Fact]
    public void An_endless_address_is_refused() =>
        Assert.Throws<PushSubscriptionInvalid>(() => Create("https://fcm.googleapis.com/" + new string('a', PushSubscription.MaxEndpointLength)));

    private static PushSubscription Create(string endpoint) => PushSubscription.Create(Guid.CreateVersion7(), Guid.CreateVersion7(), endpoint, Now);
}