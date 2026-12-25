// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.DomainPrimitives;

/// <summary>
/// Specifies that a struct is a distance domain primitive.
/// Equivalent to: <c>[NumericPrimitive&lt;double&gt;] [PrimitiveRange(0, double.MaxValue)]</c>.
/// </summary>
/// <remarks>
/// Represents distance in meters (SI unit). No upper bound by default — suitable for geographic
/// distances. Override <see cref="Max"/> for domain-specific constraints.
/// </remarks>
[AttributeUsage(AttributeTargets.Struct, AllowMultiple = false, Inherited = false)]
public sealed class DistanceAttribute : Attribute
{
    /// <summary>Gets or sets the minimum allowed distance in meters.</summary>
    /// <value>The inclusive lower bound in meters. The default value is <c>0</c>.</value>
    public double Min { get; set; }

    /// <summary>Gets or sets the maximum allowed distance in meters.</summary>
    /// <value>The inclusive upper bound in meters. The default value is <see cref="double.MaxValue"/>.</value>
    public double Max { get; set; } = double.MaxValue;
}
