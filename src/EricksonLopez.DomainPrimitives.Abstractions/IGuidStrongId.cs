// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.DomainPrimitives;

/// <summary>
/// Defines the contract for strongly-typed identifiers backed by a <see cref="Guid"/>
/// that support parameterless generation of unique values via <c>Create()</c>.
/// </summary>
/// <typeparam name="TSelf">The concrete strong ID type (CRTP pattern).</typeparam>
public interface IGuidStrongId<TSelf> : IStrongId<TSelf, Guid>
    where TSelf : struct, IGuidStrongId<TSelf>
{
    /// <summary>
    /// Creates a new, unique identifier using a newly generated <see cref="Guid"/>.
    /// </summary>
    /// <returns>A new strong ID wrapping a freshly generated <see cref="Guid"/>.</returns>
    static abstract TSelf Create();
}
