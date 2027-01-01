using System.ComponentModel.DataAnnotations;
using System.Globalization;

using CvIa.Domain.JobCatalog;

namespace CvIa.Api.Admin.Requests;

/// <summary>UC-122 : un mois écrit « 2027-01 », déjà commencé dans le fuseau du service.</summary>
[AttributeUsage(AttributeTargets.Parameter)]
internal sealed class PastOrCurrentMonthAttribute : ValidationAttribute
{
    private const int OldestYear = 2000;

    public static bool TryParse(string? text, out DateOnly month) =>
        DateOnly.TryParseExact(text, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out month) && month.Year >= OldestYear;

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        var clock = (TimeProvider)validationContext.GetService(typeof(TimeProvider))!;
        var schedule = (NightSchedule)validationContext.GetService(typeof(NightSchedule))!;
        return TryParse(value as string, out var month) && month <= schedule.NightOf(clock.GetUtcNow())
            ? ValidationResult.Success
            : new ValidationResult("Un mois passé ou en cours, au format 2027-01.");
    }
}