// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.DomainPrimitives;

/// <summary>
/// Specifies that a struct is a percentage value domain primitive (0-100 scale).
/// Equivalent to: <c>[NumericPrimitive&lt;decimal&gt;] [PrimitiveRange(0, 100)]</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Struct, AllowMultiple = false, Inherited = false)]
public sealed class PercentageAttribute : Attribute
{
    /// <summary>Gets or sets the minimum allowed percentage value (inclusive).</summary>
    /// <value>The inclusive lower bound. The default value is <c>0</c>.</value>
    public double Min { get; set; }

    /// <summary>Gets or sets the maximum allowed percentage value (inclusive).</summary>
    /// <value>The inclusive upper bound. The default value is <c>100</c>.</value>
    public double Max { get; set; } = 100;
}
