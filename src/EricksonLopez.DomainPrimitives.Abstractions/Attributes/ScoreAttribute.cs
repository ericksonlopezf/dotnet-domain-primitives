// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.DomainPrimitives;

/// <summary>
/// Specifies that a struct is a score domain primitive.
/// Equivalent to: <c>[NumericPrimitive&lt;int&gt;] [PrimitiveRange(0, 100)]</c>.
/// </summary>
/// <remarks>
/// Represents a generic score on a 0-100 integer scale. For decimal scores or
/// different ranges, use <c>[NumericPrimitive&lt;T&gt;]</c> directly.
/// </remarks>
[AttributeUsage(AttributeTargets.Struct, AllowMultiple = false, Inherited = false)]
public sealed class ScoreAttribute : Attribute
{
    /// <summary>Gets or sets the minimum allowed score (inclusive).</summary>
    /// <value>The inclusive lower bound. The default value is <c>0</c>.</value>
    public int Min { get; set; }

    /// <summary>Gets or sets the maximum allowed score (inclusive).</summary>
    /// <value>The inclusive upper bound. The default value is <c>100</c>.</value>
    public int Max { get; set; } = 100;
}
