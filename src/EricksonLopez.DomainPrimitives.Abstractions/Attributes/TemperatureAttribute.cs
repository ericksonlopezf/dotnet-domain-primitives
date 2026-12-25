// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.DomainPrimitives;

/// <summary>
/// Specifies that a struct is a temperature domain primitive.
/// Equivalent to: <c>[NumericPrimitive&lt;double&gt;] [PrimitiveRange(-273.15, double.MaxValue)]</c>.
/// </summary>
/// <remarks>
/// Default minimum of -273.15°C corresponds to absolute zero (0 Kelvin).
/// This works for Celsius units. Override <see cref="Min"/> for Fahrenheit or Kelvin.
/// </remarks>
[AttributeUsage(AttributeTargets.Struct, AllowMultiple = false, Inherited = false)]
public sealed class TemperatureAttribute : Attribute
{
    /// <summary>Gets or sets the minimum allowed temperature (inclusive).</summary>
    /// <value>The inclusive lower bound. The default value is <c>-273.15</c> (absolute zero in degrees Celsius).</value>
    public double Min { get; set; } = -273.15;

    /// <summary>Gets or sets the maximum allowed temperature (inclusive).</summary>
    /// <value>The inclusive upper bound. The default value is <see cref="double.MaxValue"/>.</value>
    public double Max { get; set; } = double.MaxValue;
}
