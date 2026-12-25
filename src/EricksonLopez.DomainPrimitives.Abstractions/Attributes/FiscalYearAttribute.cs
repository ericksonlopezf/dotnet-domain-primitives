// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.DomainPrimitives;

/// <summary>
/// Specifies that a struct is a fiscal year domain primitive.
/// </summary>
[AttributeUsage(AttributeTargets.Struct, AllowMultiple = false, Inherited = false)]
public sealed class FiscalYearAttribute : Attribute
{
    /// <summary>Gets or sets the minimum valid fiscal year (inclusive).</summary>
    /// <value>The inclusive lower bound calendar year. The default value is <c>1900</c>.</value>
    public int MinYear { get; set; } = 1900;
}
