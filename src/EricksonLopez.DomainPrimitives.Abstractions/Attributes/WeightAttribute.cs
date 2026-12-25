// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.DomainPrimitives;

/// <summary>
/// Specifies that a struct is a weight domain primitive.
/// Equivalent to: <c>[NumericPrimitive&lt;double&gt;] [PrimitiveRange(0, 1000)]</c>.
/// </summary>
/// <remarks>
/// Represents weight in kilograms (SI unit). For other units, use <c>[NumericPrimitive&lt;double&gt;]</c> directly.
/// </remarks>
[AttributeUsage(AttributeTargets.Struct, AllowMultiple = false, Inherited = false)]
public sealed class WeightAttribute : Attribute
{
    /// <summary>Gets or sets the minimum allowed weight in kilograms.</summary>
    /// <value>The inclusive lower bound in kilograms. The default value is <c>0</c>.</value>
    public double Min { get; set; }

    /// <summary>Gets or sets the maximum allowed weight in kilograms.</summary>
    /// <value>The inclusive upper bound in kilograms. The default value is <c>1000</c>.</value>
    public double Max { get; set; } = 1_000;
}
