using System.Security.Cryptography;
using System.Text;

namespace ExpenseSplit.Infrastructure.Authentication;

public static class SessionTokenHasher
{
    public static string GenerateToken() =>
        Base64UrlEncode(RandomNumberGenerator.GetBytes(32));

    public static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static string Base64UrlEncode(byte[] value) =>
        Convert.ToBase64String(value).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
