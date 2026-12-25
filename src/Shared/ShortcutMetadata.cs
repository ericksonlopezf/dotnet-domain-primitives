// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.DomainPrimitives.Internal;

internal readonly struct ShortcutMetadata : IEquatable<ShortcutMetadata>
{
    public ShortcutMetadata(
        string shortcutName,
        string attributeName,
        string category,
        string backingType,
        int? minLength = null,
        int? maxLength = null,
        int? exactLength = null,
        double? rangeMin = null,
        double? rangeMax = null,
        int? precision = null,
        int? scale = null,
        bool forcesLowerCase = false,
        bool forcesUpperCase = false,
        string? pattern = null)
    {
        ShortcutName = shortcutName;
        AttributeName = attributeName;
        Category = category;
        BackingType = backingType;
        MinLength = minLength;
        MaxLength = maxLength;
        ExactLength = exactLength;
        RangeMin = rangeMin;
        RangeMax = rangeMax;
        Precision = precision;
        Scale = scale;
        ForcesLowerCase = forcesLowerCase;
        ForcesUpperCase = forcesUpperCase;
        Pattern = pattern;
    }

    public string ShortcutName { get; }
    public string AttributeName { get; }
    public string Category { get; }
    public string BackingType { get; }
    public int? MinLength { get; }
    public int? MaxLength { get; }
    public int? ExactLength { get; }
    public double? RangeMin { get; }
    public double? RangeMax { get; }
    public int? Precision { get; }
    public int? Scale { get; }
    public bool ForcesLowerCase { get; }
    public bool ForcesUpperCase { get; }
    public string? Pattern { get; }

    public bool Equals(ShortcutMetadata other) =>
        string.Equals(ShortcutName, other.ShortcutName, StringComparison.Ordinal);

    public override bool Equals(object? obj) => obj is ShortcutMetadata other && Equals(other);

    public override int GetHashCode() =>
        ShortcutName is null ? 0 : StringComparer.Ordinal.GetHashCode(ShortcutName);
}
