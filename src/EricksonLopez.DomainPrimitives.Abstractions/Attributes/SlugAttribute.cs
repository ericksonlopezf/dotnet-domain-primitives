// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.DomainPrimitives;

/// <summary>
/// Specifies that a struct is a URL slug domain primitive.
/// Equivalent to: <c>[StringPrimitive] [Trim] [LowerCase] [Regex(slug-pattern)]</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Struct, AllowMultiple = false, Inherited = false)]
public sealed class SlugAttribute : Attribute
{
    /// <summary>Gets or sets the maximum allowed slug length in characters.</summary>
    /// <value>The inclusive maximum length in characters. The default value is <c>200</c>.</value>
    public int MaxLength { get; set; } = 200;
}
