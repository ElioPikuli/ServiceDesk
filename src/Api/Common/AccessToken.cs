using System.Security.Cryptography;
using System.Text;

namespace ServiceDesk.Api.Common;

/// <summary>The secret in a customer's private link. Only its hash is stored.</summary>
public static class AccessToken
{
    // A plain SHA-256 is enough: the token is long and random, so it cannot be guessed
    // the way a password can.
    public static byte[] Hash(string token) => SHA256.HashData(Encoding.UTF8.GetBytes(token));
}
