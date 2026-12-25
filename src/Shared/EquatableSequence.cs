// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace EricksonLopez.DomainPrimitives.Internal;

internal readonly struct EquatableSequence<T> : IEquatable<EquatableSequence<T>>, IReadOnlyList<T>
    where T : IEquatable<T>
{
    private readonly ImmutableArray<T> _items;

    public EquatableSequence(ImmutableArray<T> items)
    {
        _items = items.IsDefault ? ImmutableArray<T>.Empty : items;
    }

    public ImmutableArray<T> Values => _items.IsDefault ? ImmutableArray<T>.Empty : _items;

    public int Count => Values.Length;

    public bool IsEmpty => Values.IsEmpty;

    public T this[int index] => Values[index];

    public bool Equals(EquatableSequence<T> other)
    {
        var left = Values;
        var right = other.Values;
        if (left.Length != right.Length) return false;
        for (int i = 0; i < left.Length; i++)
        {
            if (!left[i].Equals(right[i])) return false;
        }
        return true;
    }

    public override bool Equals(object? obj) => obj is EquatableSequence<T> other && Equals(other);

    public override int GetHashCode()
    {
        var arr = Values;
        unchecked
        {
            int hash = 17;
            for (int i = 0; i < arr.Length; i++)
            {
                hash = (hash * 31) + arr[i].GetHashCode();
            }
            return hash;
        }
    }

    public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)Values).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
