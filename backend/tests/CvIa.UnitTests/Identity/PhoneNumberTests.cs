using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;

namespace CvIa.UnitTests.Identity;

public sealed class PhoneNumberTests
{
    [Theory]
    [InlineData("237612345678")]
    [InlineData("+0612345678")]
    [InlineData("+237 612 345 678")]
    [InlineData("+23761234a678")]
    [InlineData("+2376")]
    [InlineData("+2376123456789012")]
    [InlineData("")]
    public void Refuses_a_number_that_is_not_in_E164_format(string raw)
    {
        Assert.Throws<PhoneNumberInvalid>(() => PhoneNumber.FromE164(raw));
    }

    [Fact]
    public void Keeps_a_valid_E164_number_as_given()
    {
        var phone = PhoneNumber.FromE164("+237612345678");

        Assert.Equal("+237612345678", phone.Value);
    }

    [Fact]
    public void Hides_all_but_the_country_prefix_and_last_two_digits_when_printed()
    {
        var phone = PhoneNumber.FromE164("+237612345678");

        Assert.Equal("+237•••••••78", phone.ToString());
    }
}