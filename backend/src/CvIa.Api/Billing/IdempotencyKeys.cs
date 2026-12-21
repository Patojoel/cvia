using System.Text.RegularExpressions;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CvIa.Api.Billing;

/// <summary>L'en-tête <c>Idempotency-Key</c>, exigé sur toute route qui crée un paiement ou débite des crédits (PRD §10).</summary>
internal static partial class IdempotencyKeys
{
    public const string HeaderName = "Idempotency-Key";
    public const string RequiredCode = "IDEMPOTENCY_KEY_REQUIRED";

    public static bool IsValid(string? key) => key is not null && Format().IsMatch(key);

    public static ProblemHttpResult Missing()
    {
        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status400BadRequest,
            Detail = "L'en-tête Idempotency-Key est absent ou mal formé (1 à 64 caractères : lettres, chiffres, - et _).",
        };
        problem.Extensions["code"] = RequiredCode;
        return TypedResults.Problem(problem);
    }

    [GeneratedRegex("^[A-Za-z0-9_-]{1,64}$")]
    private static partial Regex Format();
}