// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.DomainPrimitives.OpenApi.SourceGenerators;

[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
internal readonly struct PrimitiveInfo : IEquatable<PrimitiveInfo>
{
    public string Namespace { get; }
    public string TypeName { get; }
    public string OpenApiType { get; }
    public string OpenApiFormat { get; }
    public bool IsSmartEnum { get; }
    public bool IsLongSmartEnum { get; }
    public int? MinLength { get; }
    public int? MaxLength { get; }
    public string? Pattern { get; }
    public double? Minimum { get; }
    public double? Maximum { get; }
    public string ContainingTypePrefix { get; }

    public PrimitiveInfo(
        string @namespace,
        string typeName,
        string openApiType,
        string openApiFormat,
        bool isSmartEnum = false,
        bool isLongSmartEnum = false,
        int? minLength = null,
        int? maxLength = null,
        string? pattern = null,
        double? minimum = null,
        double? maximum = null,
        string containingTypePrefix = "")
    {
        Namespace = @namespace;
        TypeName = typeName;
        OpenApiType = openApiType;
        OpenApiFormat = openApiFormat;
        IsSmartEnum = isSmartEnum;
        IsLongSmartEnum = isLongSmartEnum;
        MinLength = minLength;
        MaxLength = maxLength;
        Pattern = pattern;
        Minimum = minimum;
        Maximum = maximum;
        ContainingTypePrefix = containingTypePrefix ?? string.Empty;
    }

    public string QualifiedTypeName
    {
        get
        {
            string typeWithContainer = string.IsNullOrEmpty(ContainingTypePrefix)
                ? TypeName
                : $"{ContainingTypePrefix}.{TypeName}";
            return Namespace == "<global namespace>"
                ? typeWithContainer
                : $"{Namespace}.{typeWithContainer}";
        }
    }

    public bool Equals(PrimitiveInfo other)
    {
        return Namespace == other.Namespace &&
               TypeName == other.TypeName &&
               OpenApiType == other.OpenApiType &&
               OpenApiFormat == other.OpenApiFormat &&
               IsSmartEnum == other.IsSmartEnum &&
               IsLongSmartEnum == other.IsLongSmartEnum &&
               MinLength == other.MinLength &&
               MaxLength == other.MaxLength &&
               Pattern == other.Pattern &&
               Nullable.Equals(Minimum, other.Minimum) &&
               Nullable.Equals(Maximum, other.Maximum) &&
               ContainingTypePrefix == other.ContainingTypePrefix;
    }

    public override bool Equals(object? obj) => obj is PrimitiveInfo other && Equals(other);

    public override int GetHashCode()
    {
        unchecked
        {
            var hashCode = Namespace.GetHashCode();
            hashCode = (hashCode * 397) ^ TypeName.GetHashCode();
            hashCode = (hashCode * 397) ^ OpenApiType.GetHashCode();
            hashCode = (hashCode * 397) ^ OpenApiFormat.GetHashCode();
            hashCode = (hashCode * 397) ^ IsSmartEnum.GetHashCode();
            hashCode = (hashCode * 397) ^ IsLongSmartEnum.GetHashCode();
            hashCode = (hashCode * 397) ^ MinLength.GetHashCode();
            hashCode = (hashCode * 397) ^ MaxLength.GetHashCode();
            hashCode = (hashCode * 397) ^ (Pattern?.GetHashCode() ?? 0);
            hashCode = (hashCode * 397) ^ Minimum.GetHashCode();
            hashCode = (hashCode * 397) ^ Maximum.GetHashCode();
            hashCode = (hashCode * 397) ^ ContainingTypePrefix.GetHashCode();
            return hashCode;
        }
    }
}
