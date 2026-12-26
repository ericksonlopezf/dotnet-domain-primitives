// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.DomainPrimitives.AspNetCore.SourceGenerators;

[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
internal readonly struct PrimitiveInfo : IEquatable<PrimitiveInfo>
{
    public string Namespace { get; }
    public string TypeName { get; }
    public string ContainingTypePrefix { get; }

    public PrimitiveInfo(string ns, string typeName, string containingTypePrefix = "")
    {
        Namespace = ns;
        TypeName = typeName;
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
        => Namespace == other.Namespace &&
           TypeName == other.TypeName &&
           ContainingTypePrefix == other.ContainingTypePrefix;

    public override bool Equals(object? obj) => obj is PrimitiveInfo other && Equals(other);

    public override int GetHashCode()
    {
        unchecked
        {
            var hash = (Namespace.GetHashCode() * 397) ^ TypeName.GetHashCode();
            return (hash * 397) ^ ContainingTypePrefix.GetHashCode();
        }
    }
}
