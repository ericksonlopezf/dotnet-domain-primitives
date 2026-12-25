// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.DomainPrimitives;

/// <summary>
/// Specifies that a struct is a quantity domain primitive.
/// Equivalent to: <c>[NumericPrimitive&lt;int&gt;] [PrimitiveRange(0, int.MaxValue)]</c>.
/// </summary>
/// <remarks>
/// Represents a non-negative integer count (units in stock, items ordered, etc.).
/// </remarks>
[AttributeUsage(AttributeTargets.Struct, AllowMultiple = false, Inherited = false)]
public sealed class QuantityAttribute : Attribute
{
    /// <summary>Gets or sets the minimum allowed quantity (inclusive).</summary>
    /// <value>The inclusive lower bound. The default value is <c>0</c>.</value>
    public int Min { get; set; }

    /// <summary>Gets or sets the maximum allowed quantity (inclusive).</summary>
    /// <value>The inclusive upper bound. The default value is <see cref="int.MaxValue"/>.</value>
    public int Max { get; set; } = int.MaxValue;
}
