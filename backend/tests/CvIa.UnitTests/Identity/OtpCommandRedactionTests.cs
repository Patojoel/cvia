using CvIa.Application.Identity.Commands.RequestOtpCode;
using CvIa.Application.Identity.Commands.RequestPhoneNumberCode;
using CvIa.Domain.Identity;

namespace CvIa.UnitTests.Identity;

public sealed class OtpCommandRedactionTests
{
    [Fact]
    public void UC111_R5_a_code_request_never_shows_its_number_when_printed()
    {
        var signIn = new RequestOtpCodeCommand("CM", "612345678", OtpChannel.WhatsApp, UiLanguage.Fr, "2026-12-20", null);
        var add = new RequestPhoneNumberCodeCommand(Guid.Empty, "CM", "612345678", OtpChannel.WhatsApp, null);

        Assert.Equal(nameof(RequestOtpCodeCommand), signIn.ToString());
        Assert.Equal(nameof(RequestPhoneNumberCodeCommand), add.ToString());
    }
}