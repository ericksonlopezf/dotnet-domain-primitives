// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;

namespace EricksonLopez.DomainPrimitives;

/// <summary>
/// Provides extension methods for converting collections of raw values into collections of domain primitives.
/// </summary>
public static class PrimitiveCollectionExtensions
{
    private static TPrimitive CreateElement<TPrimitive, TValue>(TValue value, int index, string paramName)
        where TPrimitive : struct, IDomainPrimitive<TPrimitive, TValue>
        where TValue : notnull
    {
        try
        {
            return TPrimitive.Create(value);
        }
        catch (DomainPrimitiveValidationException ex)
        {
            throw new ArgumentException(
                $"Element at index {index} failed validation: [{ex.Error.Code}] {ex.Error.Message}",
                paramName, ex);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            TPrimitive.TryCreate(value, out _, out var err);
            var detail = err.IsError ? $"[{err.Code}] {err.Message}" : ex.Message;
            throw new ArgumentException(
                $"Element at index {index} failed validation: {detail}",
                paramName, ex);
        }
    }

    private static TPrimitive InvokeFactoryElement<TPrimitive, TValue>(Func<TValue, TPrimitive> factory, TValue value, int index, string paramName)
        where TPrimitive : struct
        where TValue : notnull
    {
        try
        {
            return factory(value);
        }
        catch (DomainPrimitiveValidationException ex)
        {
            throw new ArgumentException(
                $"Element at index {index} failed validation: [{ex.Error.Code}] {ex.Error.Message}",
                paramName, ex);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            throw new ArgumentException(
                $"Element at index {index} failed validation: {ex.Message}",
                paramName, ex);
        }
    }

    /// <summary>
    /// Creates a <see cref="List{T}"/> of domain primitives by creating each element from the corresponding raw value.
    /// </summary>
    /// <remarks>
    /// Each element is created via <c>Create</c>, which applies
    /// normalization and validation. Creation stops at the first invalid value.
    /// </remarks>
    /// <typeparam name="TPrimitive">The domain primitive struct type to create.</typeparam>
    /// <typeparam name="TValue">The raw backing value type.</typeparam>
    /// <param name="values">The sequence of raw values to convert.</param>
    /// <returns>
    /// A new <see cref="List{T}"/> containing one validated domain primitive for each element in <paramref name="values"/>.
    /// Never returns <see langword="null"/> but may be empty if the source sequence is empty.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="values"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">An element in <paramref name="values"/> fails domain validation rules.</exception>
    public static List<TPrimitive> ToDomainPrimitiveList<TPrimitive, TValue>(
        this IEnumerable<TValue> values)
        where TPrimitive : struct, IDomainPrimitive<TPrimitive, TValue>
        where TValue : notnull
    {
        ArgumentNullException.ThrowIfNull(values);

        var list = new List<TPrimitive>(values is ICollection<TValue> collection ? collection.Count : 4);
        int index = 0;
        foreach (var value in values)
        {
            list.Add(CreateElement<TPrimitive, TValue>(value, index, nameof(values)));
            index++;
        }
        return list;
    }

    /// <summary>
    /// Creates an array of domain primitives by creating each element from the corresponding raw value.
    /// </summary>
    /// <remarks>
    /// For sequences that implement <see cref="ICollection{T}"/>, the output array
    /// is pre-allocated to the exact count. For other enumerables, elements are buffered before conversion.
    /// </remarks>
    /// <typeparam name="TPrimitive">The domain primitive struct type to create.</typeparam>
    /// <typeparam name="TValue">The raw backing value type.</typeparam>
    /// <param name="values">The sequence of raw values to convert.</param>
    /// <returns>
    /// A new array containing one validated domain primitive for each element in <paramref name="values"/>.
    /// Never returns <see langword="null"/> but may be empty if the source sequence is empty.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="values"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">An element in <paramref name="values"/> fails domain validation rules.</exception>
    public static TPrimitive[] ToDomainPrimitiveArray<TPrimitive, TValue>(
        this IEnumerable<TValue> values)
        where TPrimitive : struct, IDomainPrimitive<TPrimitive, TValue>
        where TValue : notnull
    {
        ArgumentNullException.ThrowIfNull(values);

        if (values is ICollection<TValue> collection)
        {
            var array = new TPrimitive[collection.Count];
            int i = 0;
            foreach (var value in collection)
            {
                array[i] = CreateElement<TPrimitive, TValue>(value, i, nameof(values));
                i++;
            }
            return array;
        }

        var list = new List<TPrimitive>(capacity: 8);
        int index = 0;
        foreach (var value in values)
        {
            list.Add(CreateElement<TPrimitive, TValue>(value, index, nameof(values)));
            index++;
        }
        return list.ToArray();
    }

    /// <summary>
    /// Creates a <see cref="List{T}"/> of domain primitives by invoking <paramref name="factory"/> for each raw value.
    /// </summary>
    /// <remarks>
    /// Use this overload when applying a custom factory or projection delegate to each element.
    /// </remarks>
    /// <typeparam name="TPrimitive">The domain primitive struct type to create.</typeparam>
    /// <typeparam name="TValue">The raw backing value type.</typeparam>
    /// <param name="values">The sequence of raw values to convert.</param>
    /// <param name="factory">The factory delegate used to construct each domain primitive.</param>
    /// <returns>A new <see cref="List{T}"/> containing one domain primitive for each element in <paramref name="values"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="values"/> or <paramref name="factory"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">An element in <paramref name="values"/> fails domain validation.</exception>
    public static List<TPrimitive> ToDomainPrimitiveList<TPrimitive, TValue>(
        this IEnumerable<TValue> values,
        Func<TValue, TPrimitive> factory)
        where TPrimitive : struct
        where TValue : notnull
    {
        ArgumentNullException.ThrowIfNull(values);
        ArgumentNullException.ThrowIfNull(factory);

        var list = new List<TPrimitive>(values is ICollection<TValue> collection ? collection.Count : 4);
        int index = 0;
        foreach (var value in values)
        {
            list.Add(InvokeFactoryElement(factory, value, index, nameof(values)));
            index++;
        }
        return list;
    }

    /// <summary>
    /// Creates an array of domain primitives by invoking <paramref name="factory"/> for each raw value.
    /// </summary>
    /// <remarks>
    /// Use this overload when applying a custom factory or projection delegate to each element.
    /// </remarks>
    /// <typeparam name="TPrimitive">The domain primitive struct type to create.</typeparam>
    /// <typeparam name="TValue">The raw backing value type.</typeparam>
    /// <param name="values">The sequence of raw values to convert.</param>
    /// <param name="factory">The factory delegate used to construct each domain primitive.</param>
    /// <returns>A new array containing one domain primitive for each element in <paramref name="values"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="values"/> or <paramref name="factory"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">An element in <paramref name="values"/> fails domain validation.</exception>
    public static TPrimitive[] ToDomainPrimitiveArray<TPrimitive, TValue>(
        this IEnumerable<TValue> values,
        Func<TValue, TPrimitive> factory)
        where TPrimitive : struct
        where TValue : notnull
    {
        ArgumentNullException.ThrowIfNull(values);
        ArgumentNullException.ThrowIfNull(factory);

        if (values is ICollection<TValue> collection)
        {
            var array = new TPrimitive[collection.Count];
            int i = 0;
            foreach (var value in collection)
            {
                array[i] = InvokeFactoryElement(factory, value, i, nameof(values));
                i++;
            }
            return array;
        }

        var list = new List<TPrimitive>(capacity: 8);
        int index = 0;
        foreach (var value in values)
        {
            list.Add(InvokeFactoryElement(factory, value, index, nameof(values)));
            index++;
        }
        return list.ToArray();
    }

    /// <summary>
    /// Creates an array of domain primitives by creating each element from the corresponding raw value in a <see cref="System.ReadOnlySpan{T}"/>.
    /// </summary>
    /// <remarks>
    /// Prefer this overload over <see cref="ToDomainPrimitiveArray{TPrimitive,TValue}(IEnumerable{TValue})"/>
    /// when the source is already a span, as it avoids enumeration overhead.
    /// </remarks>
    /// <typeparam name="TPrimitive">The domain primitive struct type to create.</typeparam>
    /// <typeparam name="TValue">The raw backing value type.</typeparam>
    /// <param name="values">The span of raw values to convert.</param>
    /// <returns>
    /// A new array containing one validated domain primitive for each element in <paramref name="values"/>.
    /// Never returns <see langword="null"/> but may be empty if <paramref name="values"/> is empty.
    /// </returns>
    /// <exception cref="ArgumentException">Any element in <paramref name="values"/> fails the domain validation rules.</exception>
    public static TPrimitive[] ToDomainPrimitiveArray<TPrimitive, TValue>(
        this System.ReadOnlySpan<TValue> values)
        where TPrimitive : struct, IDomainPrimitive<TPrimitive, TValue>
        where TValue : notnull
    {
        var array = new TPrimitive[values.Length];
        for (int i = 0; i < values.Length; i++)
        {
            array[i] = CreateElement<TPrimitive, TValue>(values[i], i, nameof(values));
        }
        return array;
    }
}
