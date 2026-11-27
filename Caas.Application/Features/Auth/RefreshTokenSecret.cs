using System.Security.Cryptography;
using System.Text;

namespace Caas.Application.Features.Auth;

/// <summary>Creates and hashes opaque refresh token values. 256 random bits need no salt or slow hash.</summary>
public static class RefreshTokenSecret
{
    private const int SizeInBytes = 32;

    public static string Generate() =>
        Base64UrlEncode(RandomNumberGenerator.GetBytes(SizeInBytes));

    public static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
