using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace ServiceDesk.Api.Common;

/// <summary>
/// How a phone number and an email must be written. The front end checks the same in validation.ts.
/// The patterns start at the beginning of the text and never look at a character many times, so a
/// very long value cannot keep the server busy.
/// </summary>
public static partial class ContactFormats
{
    /// <summary>Ten digits starting with 0. Spaces, dashes and brackets between them are fine.</summary>
    [GeneratedRegex(@"^[ (]*0(?:[ ()\-]*[0-9]){9} *$")]
    private static partial Regex Phone();

    /// <summary>
    /// English letters, digits and the usual signs, then @ and a domain with at least one dot.
    /// Dots cannot come first, last or twice in a row.
    /// </summary>
    [GeneratedRegex(
        @"^ *[A-Za-z0-9!#$%&'*+/=?^_`{|}~\-]+(?:\.[A-Za-z0-9!#$%&'*+/=?^_`{|}~\-]+)*" +
        @"@(?:[A-Za-z0-9](?:[A-Za-z0-9\-]{0,61}[A-Za-z0-9])?\.)+[A-Za-z][A-Za-z0-9\-]{0,61}[A-Za-z0-9] *$")]
    private static partial Regex Email();

    public static bool IsPhone(string text) => Phone().IsMatch(text);

    public static bool IsEmail(string text) => Email().IsMatch(text);
}

[AttributeUsage(AttributeTargets.Property)]
public sealed class PhoneFormatAttribute()
    : ValidationAttribute("The {0} field must be a phone number with 10 digits that starts with 0.")
{
    // An empty value is the business of [Required].
    public override bool IsValid(object? value) =>
        value is not string { Length: > 0 } text || ContactFormats.IsPhone(text);
}

[AttributeUsage(AttributeTargets.Property)]
public sealed class EmailFormatAttribute()
    : ValidationAttribute("The {0} field must be an email address such as name@example.com.")
{
    // An empty value is the business of [Required].
    public override bool IsValid(object? value) =>
        value is not string { Length: > 0 } text || ContactFormats.IsEmail(text);
}
