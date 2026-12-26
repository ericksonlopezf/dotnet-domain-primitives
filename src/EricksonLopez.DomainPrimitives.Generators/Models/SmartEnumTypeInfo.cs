// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.DomainPrimitives.Generators.Models;

/// <summary>
/// Equatable model representing a Smart Enum type to generate.
/// </summary>
internal sealed record SmartEnumTypeInfo(
    string Namespace,
    string TypeName,
    string BackingTypeName,
    EquatableArray<string> MemberNames,
    bool IsReferenceType,
    EquatableArray<string> ContainingTypes = default,
    string? CustomExceptionType = null,
    string Accessibility = "public") : IEquatable<SmartEnumTypeInfo>
{
    public SmartEnumTypeInfo(
        string @namespace,
        string typeName,
        string backingTypeName,
        EquatableArray<string> memberNames,
        bool isReferenceType,
        string? customExceptionType)
        : this(@namespace, typeName, backingTypeName, memberNames, isReferenceType, default, customExceptionType)
    {
    }

    public string FullName => string.IsNullOrEmpty(Namespace) ? TypeName : $"{Namespace}.{TypeName}";
}
