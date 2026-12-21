using CvIa.Api.Identity.Google;
using CvIa.Application.Identity.Commands.SignInWithGoogle;

namespace CvIa.Api.Identity.Mappers;

internal static class SignInWithGoogleMapper
{
    public static SignInWithGoogleCommand ToCommand(string authorizationCode, GoogleSignInState state) =>
        new(authorizationCode, state.CodeVerifier, state.CountryCode, state.UiLanguage, state.TermsVersion, state.ReferralCode);
}