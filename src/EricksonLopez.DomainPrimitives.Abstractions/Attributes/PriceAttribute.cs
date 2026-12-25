// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.DomainPrimitives;

/// <summary>
/// Specifies that a struct is a price domain primitive.
/// Equivalent to: <c>[NumericPrimitive&lt;decimal&gt;] [PrimitiveRange(0, double.MaxValue)]</c>
/// with addition and subtraction operators.
/// </summary>
/// <remarks>
/// Differs from <see cref="MoneyAttribute"/> in that it does not carry a currency code.
/// Use <see cref="MoneyAttribute"/> when the currency is part of the domain concept.
/// </remarks>
[AttributeUsage(AttributeTargets.Struct, AllowMultiple = false, Inherited = false)]
public sealed class PriceAttribute : Attribute
{
    /// <summary>Gets or sets the minimum allowed price (inclusive).</summary>
    /// <value>The inclusive lower bound. The default value is <c>0</c>.</value>
    public double Min { get; set; }

    /// <summary>Gets or sets the maximum allowed price (inclusive).</summary>
    /// <value>The inclusive upper bound. The default value is <see cref="double.MaxValue"/>.</value>
    public double Max { get; set; } = double.MaxValue;
}
