using System.Security.Cryptography;

using CvIa.Application.Identity.Ports;

namespace CvIa.Infrastructure.Identity.Providers;

internal sealed class RandomOneTimeCodeGenerator : IOneTimeCodeGenerator
{
    public string Generate() => RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6", System.Globalization.CultureInfo.InvariantCulture);
}