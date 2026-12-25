// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.DomainPrimitives;


/// <summary>
/// Base record class for complex multi-property Value Objects — types defined by their structural equality.
/// </summary>
/// <remarks>
/// <para>
/// A value object has no identity — two value objects are equal if all their
/// components are equal. Value objects must be immutable.
/// </para>
/// <para>
/// By inheriting from this <c>record class</c>, the compiler automatically generates
/// <see cref="IEquatable{T}.Equals(T)"/> and <see cref="object.GetHashCode"/>
/// that provide value equality over all properties and fields, with zero boxing allocations.
/// </para>
/// <para>
/// When to use <c>ValueObject</c> vs source-generator attributes:
/// <list type="table">
///   <listheader><term>Use case</term><description>Recommended approach</description></listheader>
///   <item>
///     <term>Single-wrapping primitive (string, int, Guid, decimal, DateOnly...)</term>
///     <description>Source-generator attributes: <c>[StringPrimitive]</c>, <c>[Money]</c>, <c>[StrongId]</c>, etc.</description>
///   </item>
///   <item>
///     <term>Complex multi-property value object (e.g., Money + Currency, Address)</term>
///     <description>Inherit from <c>ValueObject</c> as a <c>sealed record</c>.</description>
///   </item>
/// </list>
/// </para>
/// <para>
/// Important: The source-generated primitives (e.g., <c>[Money]</c> generates a <c>readonly record struct Money</c>)
/// are independent value types and do not inherit from <c>ValueObject</c>.
/// <c>ValueObject</c> is a heap-allocated <c>record class</c>, while generated primitives are stack-allocated <c>record struct</c>s.
/// </para>
/// <code>
/// // ✅ Correct — complex multi-property value object (use ValueObject base)
/// public sealed record Money(decimal Amount, string Currency) : ValueObject;
///
/// // ✅ Correct — single-wrapping primitive (use source generator attribute)
/// [Money]
/// public partial struct ProductPrice;  // generates: readonly partial record struct ProductPrice
/// </code>
/// </remarks>
public abstract record class ValueObject
{
    /// <summary>
    /// Compares two sequence components for structural element-by-element equality.
    /// Use inside custom <c>Equals</c> overrides when a derived <see cref="ValueObject"/> contains collection properties.
    /// </summary>
    /// <typeparam name="T">The sequence element type.</typeparam>
    /// <param name="left">The first sequence.</param>
    /// <param name="right">The second sequence.</param>
    /// <returns><see langword="true"/> if both sequences are null or contain equal elements in the same order; otherwise <see langword="false"/>.</returns>
    protected static bool SequenceEqual<T>(System.Collections.Generic.IEnumerable<T>? left, System.Collections.Generic.IEnumerable<T>? right)
    {
        if (ReferenceEquals(left, right)) return true;
        if (left is null || right is null) return false;
        return System.Linq.Enumerable.SequenceEqual(left, right);
    }

    /// <summary>
    /// Computes an order-sensitive structural hash code over a sequence component.
    /// Use inside custom <c>GetHashCode</c> overrides when a derived <see cref="ValueObject"/> contains collection properties.
    /// </summary>
    /// <typeparam name="T">The sequence element type.</typeparam>
    /// <param name="source">The sequence whose elements contribute to the hash code.</param>
    /// <returns>A deterministic structural hash code for <paramref name="source"/>.</returns>
    protected static int SequenceHashCode<T>(System.Collections.Generic.IEnumerable<T>? source)
    {
        if (source is null) return 0;
        var comparer = System.Collections.Generic.EqualityComparer<T>.Default;
        int hash = 17;
        foreach (var item in source)
        {
            unchecked
            {
                hash = (hash * 31) + (item is null ? 0 : comparer.GetHashCode(item));
            }
        }
        return hash;
    }
}


