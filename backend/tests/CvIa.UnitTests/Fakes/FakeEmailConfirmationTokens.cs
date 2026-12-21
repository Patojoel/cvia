using CvIa.Application.Identity.Ports;

namespace CvIa.UnitTests.Fakes;

/// <summary>Jetons prévisibles : <c>token-1</c>, <c>token-2</c>… dont l'empreinte est celle du <see cref="FakeIdentityHasher"/>.</summary>
internal sealed class FakeEmailConfirmationTokens(FakeIdentityHasher hasher) : IEmailConfirmationTokenGenerator
{
    private int _next;

    public NewEmailConfirmationToken New()
    {
        var value = $"token-{++_next}";
        return new NewEmailConfirmationToken(value, hasher.HashEmailToken(value));
    }
}

internal sealed class FakeEmailConfirmationLinks : IEmailConfirmationLinks
{
    public string For(string token) => $"https://front.test/email/confirm?token={token}";
}