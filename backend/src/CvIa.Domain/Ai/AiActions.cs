namespace CvIa.Domain.Ai;

/// <summary>UC-082 : un code stable par type d'appel au modèle, repris par la contrainte CHECK d'<c>ai_calls</c>.</summary>
public static class AiActions
{
    public const string Rewrite = "cv.rewrite";
    public const string Transcribe = "cv.transcribe";
    public const string Read = "cv.read";
    public const string Compose = "cv.compose";
    public const string Improve = "cv.improve";
    public const string JobChoices = "cv.job_choices";
    public const string OfferGrid = "cv.offer_grid";
    public const string OfferJudge = "cv.offer_judge";
    public const string Review = "cv.review";
    public const string RankOffers = "cv.rank_offers";
    public const string TailorProfile = "cv.tailor_profile";
    public const string TailorExperiences = "cv.tailor_experiences";
    public const string TailorSkills = "cv.tailor_skills";
    public const string TailorCheck = "cv.tailor_check";
    public const string Translate = "cv.translate";
    public const string Letter = "cv.letter";
    public const string Message = "cv.message";
    public const string DescribeProject = "portfolio.describe";
    public const string OfferRead = "offer.read";
    public const string PhotoRetouch = "photo.retouch";
    public const string PostingRead = "posting.read";
    public const string TradeClassify = "trade.classify";

    public static readonly IReadOnlyList<string> All =
    [
        Rewrite, Transcribe, Read, Compose, Improve, JobChoices, OfferGrid, OfferJudge, Review, RankOffers, TailorProfile,
        TailorExperiences, TailorSkills, TailorCheck, Translate, Letter, Message, DescribeProject, OfferRead, PhotoRetouch, PostingRead,
        TradeClassify,
    ];
}