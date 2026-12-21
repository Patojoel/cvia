namespace CvIa.Api.Shared.RateLimiting;

internal static class RateLimitPolicies
{
    public const string OtpPerIp = "otp-ip";
    public const string AuthPerIp = "auth-ip";
    public const string Session = "session";
    public const string EmailPerUser = "email-user";
    public const string PaymentsPerUser = "payment-user";
    public const string WebhooksPerIp = "webhook-ip";
}