// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.DomainPrimitives;

/// <summary>
/// Specifies that a struct is a date- or time-backed domain primitive.
/// </summary>
/// <remarks>
/// <para>
/// Use this attribute for temporal values that carry domain-specific validation
/// or calculation rules. Use <see cref="Kind"/> to select the backing type.
/// </para>
/// <para>
/// For domain-specific date types, use shortcut attributes like
/// <see cref="BirthDateAttribute"/>, <see cref="ExpirationDateAttribute"/>.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// [DatePrimitive(Kind = DatePrimitiveKind.DateOnly)]
/// public readonly partial record struct RegistrationDate;
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Struct, AllowMultiple = false, Inherited = false)]
public sealed class DatePrimitiveAttribute : Attribute
{
    /// <summary>
    /// Gets or sets the backing temporal type.
    /// </summary>
    /// <value>One of the <see cref="DatePrimitiveKind"/> values. The default value is <see cref="DatePrimitiveKind.DateOnly"/>.</value>
    public DatePrimitiveKind Kind { get; set; } = DatePrimitiveKind.DateOnly;

    /// <summary>
    /// Gets or sets a value indicating whether only past dates or times are allowed (strictly before current UTC time).
    /// </summary>
    /// <value><see langword="true"/> to restrict values to the past; otherwise, <see langword="false"/>. The default value is <see langword="false"/>.</value>
    public bool PastOnly { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether only future dates or times are allowed (strictly after current UTC time).
    /// </summary>
    /// <value><see langword="true"/> to restrict values to the future; otherwise, <see langword="false"/>. The default value is <see langword="false"/>.</value>
    public bool FutureOnly { get; set; }
}


