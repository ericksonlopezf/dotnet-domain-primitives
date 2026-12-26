// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.DomainPrimitives;

/// <summary>
/// Specifies that a struct is a username domain primitive.
/// Equivalent to: <c>[StringPrimitive] [Trim] [Regex(alphanumeric + ._-)]</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Struct, AllowMultiple = false, Inherited = false)]
public sealed class UsernameAttribute : Attribute
{
    /// <summary>Gets or sets the minimum allowed username length in characters.</summary>
    /// <value>The inclusive minimum length in characters. The default value is <c>3</c>.</value>
    public int MinLength { get; set; } = 3;

    /// <summary>Gets or sets the maximum allowed username length in characters.</summary>
    /// <value>The inclusive maximum length in characters. The default value is <c>50</c>.</value>
    public int MaxLength { get; set; } = 50;
}
