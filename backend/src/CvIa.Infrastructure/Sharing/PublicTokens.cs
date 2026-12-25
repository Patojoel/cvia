using System.Buffers.Text;
using System.Security.Cryptography;

using CvIa.Application.Sharing.Ports;

namespace CvIa.Infrastructure.Sharing;

/// <summary>16 octets au hasard en base64url : 22 caractères.</summary>
internal sealed class PublicTokens : IPublicTokens
{
    public string Next() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(16));
}