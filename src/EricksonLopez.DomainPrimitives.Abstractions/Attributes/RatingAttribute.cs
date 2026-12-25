// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.DomainPrimitives;

/// <summary>
/// Specifies that a struct is a rating domain primitive.
/// Equivalent to: <c>[NumericPrimitive&lt;decimal&gt;] [PrimitiveRange(0, 5)]</c>.
/// </summary>
/// <remarks>
/// Represents a star rating on a 0–5 scale with decimal precision (e.g., 4.5 stars).
/// Adjust <see cref="Min"/>, <see cref="Max"/>, and <see cref="Scale"/> for other rating systems (e.g., 1–10).
/// </remarks>
[AttributeUsage(AttributeTargets.Struct, AllowMultiple = false, Inherited = false)]
public sealed class RatingAttribute : Attribute
{
    /// <summary>Gets or sets the minimum allowed rating value (inclusive).</summary>
    /// <value>The inclusive lower bound. The default value is <c>0</c>.</value>
    public double Min { get; set; }

    /// <summary>Gets or sets the maximum allowed rating value (inclusive).</summary>
    /// <value>The inclusive upper bound. The default value is <c>5</c>.</value>
    public double Max { get; set; } = 5;

    /// <summary>
    /// Gets or sets the maximum number of fractional decimal places allowed.
    /// Use <c>0</c> for whole-number-only ratings.
    /// </summary>
    /// <value>The maximum decimal scale. The default value is <c>1</c>.</value>
    public int Scale { get; set; } = 1;
}
