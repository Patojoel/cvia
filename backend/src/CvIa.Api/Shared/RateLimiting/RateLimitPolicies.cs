namespace CvIa.Api.Shared.RateLimiting;

internal static class RateLimitPolicies
{
    public const string OtpPerIp = "otp-ip";
    public const string AuthPerIp = "auth-ip";
    public const string Session = "session";
    public const string EmailPerUser = "email-user";
    public const string PaymentsPerUser = "payment-user";
    public const string WebhooksPerIp = "webhook-ip";
    public const string AiJobsPerUser = "ai-job-user";
    public const string JobOffersPerUser = "job-offer-user";
    public const string JobSearchesPerUser = "job-search-user";

    /// <summary>UC-121 R14 : le compte gratuit des offres.</summary>
    public const string JobSearchCountsPerUser = "job-search-count-user";
    public const string JobSearchReadsPerUser = "job-search-read-user";
    public const string OfferComparisonsPerUser = "offer-comparison-user";
    public const string CvScoresPerUser = "cv-score-user";
    public const string AssistantPerUser = "ai-user";
    public const string JobChoicesPerUser = "job-choices-user";
    public const string DocumentsPerUser = "document-user";
    public const string CvEditsPerUser = "cv-edit-user";
    public const string MyImagesPerUser = "my-image-user";
    public const string MyOffersPerUser = "my-offers-user";
    public const string MyHistoriesPerUser = "my-history-user";
    public const string ApplicationsPerUser = "application-user";
    public const string DataExportsPerUser = "data-export-user";
    public const string SiteAddressesPerUser = "site-address-user";
    public const string PublicPagesPerIp = "public-page-ip";
    public const string PublicImagesPerIp = "public-image-ip";
    public const string PublicFilesPerIp = "public-file-ip";
    public const string AdminPerUser = "admin-user";
}