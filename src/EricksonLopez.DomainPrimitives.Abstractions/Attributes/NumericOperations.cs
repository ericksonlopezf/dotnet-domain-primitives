// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.DomainPrimitives;

/// <summary>
/// Defines the allowed arithmetic operations for a numeric domain primitive.
/// </summary>
/// <remarks>
/// This enumeration supports bitwise combination of its member values.
/// Use <see cref="None"/> to disallow all arithmetic operators.
/// </remarks>
[Flags]
public enum NumericOperations
{
    /// <summary>Specifies that no arithmetic operations are allowed.</summary>
    None = 0,
    /// <summary>Specifies that addition (<c>+</c>) is allowed.</summary>
    Addition = 1 << 0,
    /// <summary>Specifies that subtraction (<c>-</c>) is allowed.</summary>
    Subtraction = 1 << 1,
    /// <summary>Specifies that scalar multiplication (<c>*</c>) is allowed.</summary>
    ScalarMultiplication = 1 << 2,
    /// <summary>Specifies that scalar division (<c>/</c>) is allowed.</summary>
    ScalarDivision = 1 << 3,
    /// <summary>Specifies that unary negation (<c>-</c>) is allowed.</summary>
    Negation = 1 << 4,
    /// <summary>Specifies that addition, subtraction, and unary negation are allowed.</summary>
    Additive = Addition | Subtraction | Negation,
    /// <summary>Specifies that scalar multiplication and division are allowed.</summary>
    Multiplicative = ScalarMultiplication | ScalarDivision,
    /// <summary>Specifies that all arithmetic operations are allowed.</summary>
    All = Additive | Multiplicative
}
