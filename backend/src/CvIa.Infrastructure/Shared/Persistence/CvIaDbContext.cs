using CvIa.Infrastructure.Admin.Persistence;
using CvIa.Infrastructure.Ai.Persistence;
using CvIa.Infrastructure.Billing.Persistence;
using CvIa.Infrastructure.Cv.Persistence;
using CvIa.Infrastructure.Documents.Persistence;
using CvIa.Infrastructure.Identity.Persistence;
using CvIa.Infrastructure.JobAlerts.Persistence;
using CvIa.Infrastructure.JobApplications.Persistence;
using CvIa.Infrastructure.JobCatalog.Persistence;
using CvIa.Infrastructure.JobOffers.Persistence;
using CvIa.Infrastructure.JobSearches.Persistence;
using CvIa.Infrastructure.Notifications.Persistence;
using CvIa.Infrastructure.Portfolios.Persistence;
using CvIa.Infrastructure.Referrals.Persistence;
using CvIa.Infrastructure.Shared.Outbox;
using CvIa.Infrastructure.Sharing.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Shared.Persistence;

public sealed class CvIaDbContext(DbContextOptions<CvIaDbContext> options) : DbContext(options)
{
    internal DbSet<OutboxMessageRecord> OutboxMessages => Set<OutboxMessageRecord>();

    internal DbSet<ProcessedEventRecord> ProcessedEvents => Set<ProcessedEventRecord>();

    internal DbSet<ActivePromptVersionRecord> ActivePromptVersions => Set<ActivePromptVersionRecord>();

    internal DbSet<AiCallRecord> AiCalls => Set<AiCallRecord>();

    internal DbSet<AiCallResultRecord> AiCallResults => Set<AiCallResultRecord>();

    internal DbSet<AiModelPriceRecord> AiModelPrices => Set<AiModelPriceRecord>();

    internal DbSet<CountryRecord> Countries => Set<CountryRecord>();

    internal DbSet<OneTimeCodeRecord> OneTimeCodes => Set<OneTimeCodeRecord>();

    internal DbSet<OneTimeCodeCompletedStepRecord> OneTimeCodeCompletedSteps => Set<OneTimeCodeCompletedStepRecord>();

    internal DbSet<OneTimeCodeStateRecord> OneTimeCodeStates => Set<OneTimeCodeStateRecord>();

    internal DbSet<UserRecord> Users => Set<UserRecord>();

    internal DbSet<UserRegistrationRecord> UserRegistrations => Set<UserRegistrationRecord>();

    internal DbSet<UserEmailRecord> UserEmails => Set<UserEmailRecord>();

    internal DbSet<UserGoogleIdentityRecord> UserGoogleIdentities => Set<UserGoogleIdentityRecord>();

    internal DbSet<UserEmailConfirmationRecord> UserEmailConfirmations => Set<UserEmailConfirmationRecord>();

    internal DbSet<UserDeletionRecord> UserDeletions => Set<UserDeletionRecord>();

    internal DbSet<UserCountryChangeRecord> UserCountryChanges => Set<UserCountryChangeRecord>();

    internal DbSet<UserAdminRoleRecord> UserAdminRoles => Set<UserAdminRoleRecord>();

    internal DbSet<AdminAuditEntryRecord> AdminAuditEntries => Set<AdminAuditEntryRecord>();

    internal DbSet<AdminAuditChangeRecord> AdminAuditChanges => Set<AdminAuditChangeRecord>();

    internal DbSet<SessionRecord> Sessions => Set<SessionRecord>();

    internal DbSet<SessionStateRecord> SessionStates => Set<SessionStateRecord>();

    internal DbSet<SessionCompletedStepRecord> SessionCompletedSteps => Set<SessionCompletedStepRecord>();

    internal DbSet<SessionRefreshTokenRecord> SessionRefreshTokens => Set<SessionRefreshTokenRecord>();

    internal DbSet<CreditEntryRecord> CreditEntries => Set<CreditEntryRecord>();

    internal DbSet<CreditAdjustmentRecord> CreditAdjustments => Set<CreditAdjustmentRecord>();

    internal DbSet<CreditBalanceRecord> CreditBalances => Set<CreditBalanceRecord>();

    internal DbSet<CreditReservationRecord> CreditReservations => Set<CreditReservationRecord>();

    internal DbSet<CreditReservationCompletedStepRecord> CreditReservationCompletedSteps => Set<CreditReservationCompletedStepRecord>();

    internal DbSet<WelcomeBonusGrantRecord> WelcomeBonusGrants => Set<WelcomeBonusGrantRecord>();

    internal DbSet<BillingCountryRecord> BillingCountries => Set<BillingCountryRecord>();

    internal DbSet<CreditPackRecord> CreditPacks => Set<CreditPackRecord>();

    internal DbSet<UsdExchangeRateRecord> UsdExchangeRates => Set<UsdExchangeRateRecord>();

    internal DbSet<CreditPackNameRecord> CreditPackNames => Set<CreditPackNameRecord>();

    internal DbSet<PaymentMethodRecord> PaymentMethods => Set<PaymentMethodRecord>();

    internal DbSet<PaymentRecord> Payments => Set<PaymentRecord>();

    internal DbSet<PaymentStateRecord> PaymentStates => Set<PaymentStateRecord>();

    internal DbSet<PaymentCollectionRecord> PaymentCollections => Set<PaymentCollectionRecord>();

    internal DbSet<PayerRequestRecord> PayerRequests => Set<PayerRequestRecord>();

    internal DbSet<PaymentLaunchRecord> PaymentLaunches => Set<PaymentLaunchRecord>();

    internal DbSet<PaymentCompletedStepRecord> PaymentCompletedSteps => Set<PaymentCompletedStepRecord>();

    internal DbSet<GlobalCvRecord> GlobalCvs => Set<GlobalCvRecord>();

    internal DbSet<CvDraftRecord> CvDrafts => Set<CvDraftRecord>();

    internal DbSet<OccupationRecord> Occupations => Set<OccupationRecord>();

    internal DbSet<CvChoiceListRecord> CvChoiceLists => Set<CvChoiceListRecord>();

    internal DbSet<OccupationSuggestionRecord> OccupationSuggestions => Set<OccupationSuggestionRecord>();

    internal DbSet<CvImportRecord> CvImports => Set<CvImportRecord>();

    internal DbSet<CvImprovementRecord> CvImprovements => Set<CvImprovementRecord>();

    internal DbSet<TailoredCvRecord> TailoredCvs => Set<TailoredCvRecord>();

    internal DbSet<TailoredCvContentRecord> TailoredCvContents => Set<TailoredCvContentRecord>();

    internal DbSet<TailoredCvCompletedStepRecord> TailoredCvCompletedSteps => Set<TailoredCvCompletedStepRecord>();

    internal DbSet<TailoredCvSourceRecord> TailoredCvSources => Set<TailoredCvSourceRecord>();

    internal DbSet<OfferComparisonRecord> OfferComparisons => Set<OfferComparisonRecord>();

    internal DbSet<OfferAnswerRecord> OfferAnswers => Set<OfferAnswerRecord>();

    internal DbSet<OfferGridRecord> OfferGrids => Set<OfferGridRecord>();

    internal DbSet<TailoredCvScoreRecord> TailoredCvScores => Set<TailoredCvScoreRecord>();

    internal DbSet<GlobalCvScoreRecord> GlobalCvScores => Set<GlobalCvScoreRecord>();

    internal DbSet<TailoredCvVersionRecord> TailoredCvVersions => Set<TailoredCvVersionRecord>();

    internal DbSet<CoverLetterRecord> CoverLetters => Set<CoverLetterRecord>();

    internal DbSet<CoverLetterVersionRecord> CoverLetterVersions => Set<CoverLetterVersionRecord>();

    internal DbSet<WrittenMessageRecord> WrittenMessages => Set<WrittenMessageRecord>();

    internal DbSet<CvPhotoRecord> CvPhotos => Set<CvPhotoRecord>();

    internal DbSet<CvPhotoRetouchRecord> CvPhotoRetouches => Set<CvPhotoRetouchRecord>();

    internal DbSet<CvLayoutRecord> CvLayouts => Set<CvLayoutRecord>();
    internal DbSet<CvStyleRecord> CvStyles => Set<CvStyleRecord>();
    internal DbSet<CvStyleColorsRecord> CvStyleColors => Set<CvStyleColorsRecord>();

    internal DbSet<DocumentCountryRecord> DocumentCountries => Set<DocumentCountryRecord>();

    internal DbSet<DocumentCountryTemplateRecord> DocumentCountryTemplates => Set<DocumentCountryTemplateRecord>();

    internal DbSet<AiJobRecord> AiJobs => Set<AiJobRecord>();

    internal DbSet<AiJobInputRecord> AiJobInputs => Set<AiJobInputRecord>();

    internal DbSet<AiJobCompletedStepRecord> AiJobCompletedSteps => Set<AiJobCompletedStepRecord>();

    internal DbSet<JobOfferRecord> JobOffers => Set<JobOfferRecord>();

    internal DbSet<JobOfferSheetRecord> JobOfferSheets => Set<JobOfferSheetRecord>();

    internal DbSet<JobOfferLinkReadingRecord> JobOfferLinkReadings => Set<JobOfferLinkReadingRecord>();

    internal DbSet<JobSearchRecord> JobSearches => Set<JobSearchRecord>();

    internal DbSet<JobSearchResultRecord> JobSearchResults => Set<JobSearchResultRecord>();

    internal DbSet<JobSearchTaskRecord> JobSearchTasks => Set<JobSearchTaskRecord>();

    internal DbSet<ObtainedPostingRecord> ObtainedPostings => Set<ObtainedPostingRecord>();

    internal DbSet<EmptySearchRecord> EmptySearches => Set<EmptySearchRecord>();

    internal DbSet<ProviderBudgetRecord> ProviderBudgets => Set<ProviderBudgetRecord>();

    internal DbSet<JobApplicationRecord> JobApplications => Set<JobApplicationRecord>();

    internal DbSet<HiddenOfferRecord> HiddenOffers => Set<HiddenOfferRecord>();

    internal DbSet<JobApplicationSendRecord> JobApplicationSends => Set<JobApplicationSendRecord>();

    internal DbSet<JobApplicationMessageRecord> JobApplicationMessages => Set<JobApplicationMessageRecord>();

    internal DbSet<JobApplicationStepRecord> JobApplicationSteps => Set<JobApplicationStepRecord>();

    internal DbSet<PublicLinkRecord> PublicLinks => Set<PublicLinkRecord>();

    internal DbSet<PortfolioRecord> Portfolios => Set<PortfolioRecord>();

    internal DbSet<PortfolioProjectRecord> PortfolioProjects => Set<PortfolioProjectRecord>();

    internal DbSet<PortfolioImageRecord> PortfolioImages => Set<PortfolioImageRecord>();

    internal DbSet<ProjectDescriptionRecord> ProjectDescriptions => Set<ProjectDescriptionRecord>();

    internal DbSet<PortfolioStyleRecord> PortfolioStyles => Set<PortfolioStyleRecord>();

    internal DbSet<PortfolioProjectFactsRecord> PortfolioProjectFacts => Set<PortfolioProjectFactsRecord>();

    internal DbSet<PortfolioSiteRecord> PortfolioSites => Set<PortfolioSiteRecord>();

    internal DbSet<ReferralCodeRecord> ReferralCodes => Set<ReferralCodeRecord>();

    internal DbSet<ReferralRecord> Referrals => Set<ReferralRecord>();

    internal DbSet<ReferralRewardRecord> ReferralRewards => Set<ReferralRewardRecord>();

    internal DbSet<JobAlertRecord> JobAlerts => Set<JobAlertRecord>();

    internal DbSet<JobAlertOfferRecord> JobAlertOffers => Set<JobAlertOfferRecord>();


    internal DbSet<PushSubscriptionRecord> PushSubscriptions => Set<PushSubscriptionRecord>();

    internal DbSet<DailyNoticeRecord> DailyNotices => Set<DailyNoticeRecord>();

    internal DbSet<DeadlineReminderOptoutRecord> DeadlineReminderOptouts => Set<DeadlineReminderOptoutRecord>();

    internal DbSet<PreparedCountryRecord> PreparedCountries => Set<PreparedCountryRecord>();

    internal DbSet<JobSourceRecord> JobSources => Set<JobSourceRecord>();

    internal DbSet<JobSourceAccessRecord> JobSourceAccesses => Set<JobSourceAccessRecord>();

    internal DbSet<JobSourceRobotsRecord> JobSourceRobots => Set<JobSourceRobotsRecord>();

    internal DbSet<JobSourceTermsRecord> JobSourceTerms => Set<JobSourceTermsRecord>();

    internal DbSet<JobSourceStateRecord> JobSourceStates => Set<JobSourceStateRecord>();

    internal DbSet<JobSourceCompletedStepRecord> JobSourceCompletedSteps => Set<JobSourceCompletedStepRecord>();

    internal DbSet<JobSourceTrialRecord> JobSourceTrials => Set<JobSourceTrialRecord>();

    internal DbSet<SourceReadingRecord> SourceReadings => Set<SourceReadingRecord>();
    internal DbSet<SourceReadingCompletedStepRecord> SourceReadingCompletedSteps => Set<SourceReadingCompletedStepRecord>();
    internal DbSet<SourceReadingCountRecord> SourceReadingCounts => Set<SourceReadingCountRecord>();
    internal DbSet<SourcePageRecord> SourcePages => Set<SourcePageRecord>();
    internal DbSet<SourcePageReadingRecord> SourcePageReadings => Set<SourcePageReadingRecord>();
    internal DbSet<JobPostingRecord> JobPostings => Set<JobPostingRecord>();
    internal DbSet<JobPostingContentRecord> JobPostingContents => Set<JobPostingContentRecord>();
    internal DbSet<JobPostingContactRecord> JobPostingContacts => Set<JobPostingContactRecord>();
    internal DbSet<JobPostingFingerprintRecord> JobPostingFingerprints => Set<JobPostingFingerprintRecord>();
    internal DbSet<RemovedPostingRecord> RemovedPostings => Set<RemovedPostingRecord>();

    internal DbSet<TradeRecord> Trades => Set<TradeRecord>();

    internal DbSet<TradeNameRecord> TradeNames => Set<TradeNameRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
        => modelBuilder.ApplyConfigurationsFromAssembly(typeof(CvIaDbContext).Assembly);
}