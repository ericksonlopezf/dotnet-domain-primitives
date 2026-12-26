// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.DomainPrimitives;

/// <summary>
/// Specifies that a struct is a URL domain primitive.
/// Equivalent to: <c>[StringPrimitive] [Trim]</c> with <see cref="System.Uri"/> validation.
/// </summary>
[AttributeUsage(AttributeTargets.Struct, AllowMultiple = false, Inherited = false)]
public sealed class UrlAttribute : Attribute
{
    /// <summary>
    /// Gets or sets the allowed URI schemes.
    /// </summary>
    /// <value>An array of case-insensitive URI scheme names. The default value is <c>["https", "http"]</c>.</value>
    public string[] AllowedSchemes { get; set; } = ["https", "http"];
}
