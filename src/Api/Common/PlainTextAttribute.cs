using System.ComponentModel.DataAnnotations;

namespace ServiceDesk.Api.Common;

/// <summary>
/// Refuses control characters. PostgreSQL cannot store some of them, and none belong in a ticket.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class PlainTextAttribute : ValidationAttribute
{
    public PlainTextAttribute() : base("The {0} field contains characters that are not allowed.") { }

    /// <summary>Allows line breaks and tabs, for longer texts.</summary>
    public bool MultiLine { get; init; }

    public override bool IsValid(object? value) =>
        value is not string text
        || !text.Any(c => char.IsControl(c) && !(MultiLine && (c is '\n' or '\r' or '\t')));
}
