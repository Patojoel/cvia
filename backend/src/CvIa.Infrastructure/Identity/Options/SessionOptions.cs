using System.ComponentModel.DataAnnotations;

namespace CvIa.Infrastructure.Identity.Options;

/// <summary>Section <c>Identity:Session</c> : vie du refresh token et délai de grâce du jeton précédent (UC-005).</summary>
public sealed class SessionOptions
{
    public const string SectionName = "Identity:Session";

    [Range(1, 365)]
    public int LifetimeDays { get; set; } = 30;

    [Range(0, 600)]
    public int PreviousTokenGraceSeconds { get; set; } = 60;
}