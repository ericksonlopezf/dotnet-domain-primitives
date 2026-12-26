// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.DomainPrimitives;

/// <summary>
/// Specifies that a struct is a week domain primitive.
/// </summary>
[AttributeUsage(AttributeTargets.Struct, AllowMultiple = false, Inherited = false)]
public sealed class WeekAttribute : Attribute
{
    /// <summary>Gets or sets a value indicating whether ISO 8601 week numbering is used.</summary>
    /// <value><see langword="true"/> to normalize dates to ISO 8601 Monday-based week boundaries; otherwise, <see langword="false"/>. The default value is <see langword="true"/>.</value>
    public bool IsoWeekNumbering { get; set; } = true;
}
