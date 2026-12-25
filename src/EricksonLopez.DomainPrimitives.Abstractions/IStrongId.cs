// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.DomainPrimitives;

/// <summary>
/// Defines the contract for strongly-typed identifiers.
/// </summary>
/// <remarks>
/// <para>
/// Strong IDs provide type-safe identity wrappers that prevent accidental
/// interchange of identifiers (e.g., passing a <c>ProductId</c> where a
/// <c>CustomerId</c> is expected).
/// </para>
/// <para>
/// Guid-backed identifiers also implement <see cref="IGuidStrongId{TSelf}"/> for
/// parameterless creation. All strong IDs expose <c>Empty</c>.
/// </para>
/// </remarks>
/// <typeparam name="TSelf">The concrete strong ID type (CRTP pattern).</typeparam>
/// <typeparam name="TValue">The backing identity type (e.g., <see cref="Guid"/>, <see cref="int"/>, <see cref="long"/>).</typeparam>
public interface IStrongId<TSelf, TValue> : IDomainPrimitive<TSelf, TValue>
    where TSelf : struct, IStrongId<TSelf, TValue>
    where TValue : notnull
{
    /// <summary>
    /// Gets the empty or uninitialized sentinel value for this identifier type.
    /// </summary>
    /// <remarks>
    /// Equivalent to <c>default</c> for the backing type, but explicitly named
    /// for discoverability and intent.
    /// </remarks>
    static abstract TSelf Empty { get; }
}
