using CvIa.Application.Identity.Ports;

namespace CvIa.UnitTests.Fakes;

internal sealed class FixedOneTimeCodeGenerator(string code = "123456") : IOneTimeCodeGenerator
{
    public string Generate() => code;
}