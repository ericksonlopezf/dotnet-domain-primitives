// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.DomainPrimitives;

/// <summary>
/// Specifies that a struct is a height domain primitive.
/// Equivalent to: <c>[NumericPrimitive&lt;double&gt;] [PrimitiveRange(0, 300)]</c>.
/// </summary>
/// <remarks>
/// Represents height in centimeters. Maximum 300 cm covers the tallest recorded human measurements.
/// </remarks>
[AttributeUsage(AttributeTargets.Struct, AllowMultiple = false, Inherited = false)]
public sealed class HeightAttribute : Attribute
{
    /// <summary>Gets or sets the minimum allowed height in centimeters.</summary>
    /// <value>The inclusive lower bound in centimeters. The default value is <c>0</c>.</value>
    public double Min { get; set; }

    /// <summary>Gets or sets the maximum allowed height in centimeters.</summary>
    /// <value>The inclusive upper bound in centimeters. The default value is <c>300</c>.</value>
    public double Max { get; set; } = 300;
}
