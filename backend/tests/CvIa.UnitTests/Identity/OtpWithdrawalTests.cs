using CvIa.Application.Identity.Commands.RequestOtpCode;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;
using CvIa.UnitTests.Builders;
using CvIa.UnitTests.Fakes;

using Microsoft.Extensions.Time.Testing;

namespace CvIa.UnitTests.Identity;

/// <summary>UC-111 R3 : un envoi raté retire le code, sauf si quelqu'un a déjà essayé un code pendant l'envoi.</summary>
public sealed class OtpWithdrawalTests
{
    private static readonly Guid Phone = Guid.Parse("0193d5a0-0000-7000-8000-0000000000d1");

    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 26, 10, 0, 0, TimeSpan.Zero));
    private readonly RecordingOtpSender _sender = new() { FailWith = new OtpDeliveryFailed() };
    private readonly InMemoryOneTimeCodeRepository _codes = new();
    private readonly SequentialIdGenerator _ids = new();

    [Fact]
    public async Task R3_three_wrong_codes_typed_during_a_failed_send_keep_the_code_and_the_lock()
    {
        _sender.BeforeAnswer = _ => TypeThreeWrongCodes();
        await Assert.ThrowsAsync<OtpDeliveryFailed>(Ask);
        _sender.BeforeAnswer = null;
        _sender.FailWith = null;

        await Assert.ThrowsAsync<PhoneNumberLocked>(Ask);
        Assert.Single(_codes.Saved);
    }

    [Fact]
    public async Task R3_a_failed_send_that_nobody_tried_leaves_nothing_and_a_new_request_works()
    {
        await Assert.ThrowsAsync<OtpDeliveryFailed>(Ask);
        Assert.Empty(_codes.Saved);
        _sender.FailWith = null;

        await Ask();

        Assert.Single(_codes.Saved);
    }

    private Task<RequestOtpCodeResponse> Ask() =>
        new OtpRequests(new InMemoryCountryRepository(ACountry.Cameroon().Build()), _codes, new InMemoryUserRepository(), _sender, _ids, _time)
            .Handle(new RequestOtpCodeCommand("CM", "612345601", OtpChannel.Sms, UiLanguage.Fr, "2026-12-20", Phone));

    private async Task TypeThreeWrongCodes()
    {
        var hasher = new FakeIdentityHasher();
        var fingerprint = hasher.Fingerprint(PhoneNumber.FromE164("+237612345601"));
        for (var i = 0; i < 3; i++)
        {
            var code = await _codes.LockAndLoadLatest(fingerprint, TestContext.Current.CancellationToken);
            Assert.NotNull(code);
            try
            {
                code.Verify(hasher.HashCode(fingerprint, "000000"), new DeviceId(Phone), _ids.NewId(), _time.GetUtcNow(), AnOtpPolicy.Default());
            }
            catch (Exception error) when (error is OtpInvalid or PhoneNumberLockedByAttempts)
            {
                // Le refus est attendu : la tentative reste enregistrée.
            }

            await _codes.Save(code, TestContext.Current.CancellationToken);
        }
    }
}