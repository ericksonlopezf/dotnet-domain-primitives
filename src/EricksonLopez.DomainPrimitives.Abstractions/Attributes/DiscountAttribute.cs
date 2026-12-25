// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.DomainPrimitives;

/// <summary>
/// Specifies that a struct is a discount domain primitive.
/// Equivalent to: <c>[NumericPrimitive&lt;decimal&gt;] [PrimitiveRange(0, 100)]</c>.
/// </summary>
/// <remarks>
/// Represents a discount as a percentage (e.g., 15.0 for 15% off).
/// </remarks>
[AttributeUsage(AttributeTargets.Struct, AllowMultiple = false, Inherited = false)]
public sealed class DiscountAttribute : Attribute
{
    /// <summary>Gets or sets the minimum discount percentage.</summary>
    /// <value>The inclusive lower bound percentage. The default value is <c>0</c>.</value>
    public double Min { get; set; }

    /// <summary>Gets or sets the maximum discount percentage.</summary>
    /// <value>The inclusive upper bound percentage. The default value is <c>100</c>.</value>
    public double Max { get; set; } = 100;
}
