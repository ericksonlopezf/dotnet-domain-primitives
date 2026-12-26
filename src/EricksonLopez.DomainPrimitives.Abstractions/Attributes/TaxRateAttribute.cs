// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.DomainPrimitives;

/// <summary>
/// Specifies that a struct is a tax rate domain primitive.
/// Equivalent to: <c>[NumericPrimitive&lt;decimal&gt;] [PrimitiveRange(0, 100)]</c>.
/// </summary>
/// <remarks>
/// Represents a tax rate as a percentage (e.g., 21.0 for 21%). To use a 0–1 decimal
/// fraction instead, set <c>Max = 1</c>.
/// </remarks>
[AttributeUsage(AttributeTargets.Struct, AllowMultiple = false, Inherited = false)]
public sealed class TaxRateAttribute : Attribute
{
    /// <summary>Gets or sets the minimum allowed tax rate percentage (inclusive).</summary>
    /// <value>The inclusive lower bound percentage. The default value is <c>0</c>.</value>
    public double Min { get; set; }

    /// <summary>Gets or sets the maximum allowed tax rate percentage (inclusive).</summary>
    /// <value>The inclusive upper bound percentage. The default value is <c>100</c>.</value>
    public double Max { get; set; } = 100;
}
