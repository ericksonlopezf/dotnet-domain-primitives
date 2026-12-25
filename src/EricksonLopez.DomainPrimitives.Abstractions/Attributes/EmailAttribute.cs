// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.DomainPrimitives;

/// <summary>
/// Specifies that a struct is an email address domain primitive.
/// Equivalent to: <c>[StringPrimitive] [Trim] [LowerCase] [MaxLength(254)] [Regex(RFC5322)]</c>.
/// </summary>
/// <remarks>
/// <para>Generates RFC 5322-compliant email validation with automatic trimming and lowercasing.</para>
/// <para>Override <see cref="MaxLength"/> to change the default 254-character limit.</para>
/// </remarks>
/// <example>
/// <code>
/// [Email]
/// public readonly partial record struct EmailAddress;
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Struct, AllowMultiple = false, Inherited = false)]
public sealed class EmailAttribute : Attribute
{
    /// <summary>Gets or sets the maximum allowed email address length in characters (RFC 5321 path limit).</summary>
    /// <value>The inclusive maximum length in characters. The default value is <c>254</c>.</value>
    public int MaxLength { get; set; } = 254;
}
