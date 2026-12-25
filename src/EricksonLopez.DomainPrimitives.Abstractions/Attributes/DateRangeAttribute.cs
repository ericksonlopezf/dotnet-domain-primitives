// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.DomainPrimitives;

/// <summary>
/// Specifies that a struct is a date range domain primitive.
/// </summary>
/// <remarks>
/// Architectural Guidance: In Domain-Driven Design, when modeling a compound interval with both start and end timestamps and cross-property validation (<c>Start &lt;= End</c>), prefer creating a compound <see cref="ValueObjectAttribute"/> (<c>[ValueObject]</c>).
/// </remarks>
[AttributeUsage(AttributeTargets.Struct, AllowMultiple = false, Inherited = false)]
public sealed class DateRangeAttribute : Attribute
{
}
