// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.DomainPrimitives;

/// <summary>
/// Specifies that a struct is a business date domain primitive.
/// </summary>
[AttributeUsage(AttributeTargets.Struct, AllowMultiple = false, Inherited = false)]
public sealed class BusinessDateAttribute : Attribute
{
    /// <summary>Gets or sets a value indicating whether weekend dates (Saturday and Sunday) are allowed.</summary>
    /// <value><see langword="true"/> to allow weekends; otherwise, <see langword="false"/>. The default value is <see langword="false"/>.</value>
    public bool AllowWeekends { get; set; }
}
