using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace ServiceDesk.Api.Common;

/// <summary>The secret in a customer's private link. Only its hash is stored.</summary>
public static class AccessToken
{
    /// <summary>Creates a random 256-bit token that is safe to put in a link.</summary>
    public static string Create() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));

    // A plain SHA-256 is enough: the token is long and random, so it cannot be guessed
    // the way a password can.
    public static byte[] Hash(string token) => SHA256.HashData(Encoding.UTF8.GetBytes(token));
}
