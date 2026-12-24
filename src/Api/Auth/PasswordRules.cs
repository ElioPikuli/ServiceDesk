using System.Security.Cryptography;

namespace ServiceDesk.Api.Auth;

public static class PasswordRules
{
    // Length matters more than symbols, so there are no rules about character types.
    public const int MinLength = 12;

    /// <summary>Keeps very long passwords from making the server do extra work.</summary>
    public const int MaxLength = 128;

    /// <summary>A random password to hand to a user, without characters that look alike.</summary>
    public static string CreateTemporary() =>
        RandomNumberGenerator.GetString("abcdefghjkmnpqrstuvwxyzABCDEFGHJKMNPQRSTUVWXYZ23456789", 16);
}
