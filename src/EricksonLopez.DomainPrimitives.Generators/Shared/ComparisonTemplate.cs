// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.DomainPrimitives.Generators.Shared;

internal static class ComparisonTemplate
{
    public static void GenerateComparison(SourceBuilder sb, string typeName, bool isStringBacked)
    {
        sb.AppendLine("// ─── Comparison ──────────────────────────────────────────────────");
        sb.AppendLine();

        sb.AppendLine("/// <summary>");
        sb.AppendLine($"/// Compares this <see cref=\"{typeName}\"/> instance with <paramref name=\"other\"/>. Default instances order before non-default instances.");
        sb.AppendLine("/// </summary>");
        sb.AppendLine($"/// <param name=\"other\">The <see cref=\"{typeName}\"/> instance to compare with.</param>");
        sb.AppendLine("/// <returns>A signed integer indicating the relative order of this instance and <paramref name=\"other\"/>.</returns>");
        sb.AppendLine("[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]");
        sb.AppendLine($"public int CompareTo({typeName} other)");
        sb.OpenBrace();
        sb.AppendLine("if (IsDefault && other.IsDefault) return 0;");
        sb.AppendLine("if (IsDefault) return -1;");
        sb.AppendLine("if (other.IsDefault) return 1;");
        if (isStringBacked)
        {
            sb.AppendLine("if (string.Equals(_value, other._value, global::System.StringComparison.Ordinal)) return 0;");
            sb.AppendLine("return string.Compare(_value, other._value, global::System.StringComparison.Ordinal);");
        }
        else
        {
            sb.AppendLine("if (_value == other._value) return 0;");
            sb.AppendLine("return _value.CompareTo(other._value);");
        }
        sb.CloseBrace();
        sb.AppendLine();

        sb.AppendLine("/// <summary>");
        sb.AppendLine($"/// Compares this instance with a specified object, which must be <see langword=\"null\"/> or an instance of <see cref=\"{typeName}\"/>.");
        sb.AppendLine("/// </summary>");
        sb.AppendLine("/// <param name=\"obj\">The object to compare with this instance, or <see langword=\"null\"/>.</param>");
        sb.AppendLine("/// <returns>A signed integer indicating the relative order of this instance and <paramref name=\"obj\"/>.</returns>");
        sb.AppendLine($"/// <exception cref=\"global::System.ArgumentException\"><paramref name=\"obj\"/> is not of type <see cref=\"{typeName}\"/>.</exception>");
        sb.AppendLine("public int CompareTo(object? obj) => obj switch");
        sb.OpenBrace();
        sb.AppendLine("null => 1,");
        sb.AppendLine($"{typeName} other => CompareTo(other),");
        sb.AppendLine($"_ => throw new global::System.ArgumentException($\"Object must be of type {typeName}.\")");
        sb.CloseBrace(";");
        sb.AppendLine();

        sb.AppendLine("/// <summary>");
        sb.AppendLine($"/// Determines whether <paramref name=\"left\"/> is less than <paramref name=\"right\"/>.");
        sb.AppendLine("/// </summary>");
        sb.AppendLine($"/// <param name=\"left\">The first <see cref=\"{typeName}\"/> to compare.</param>");
        sb.AppendLine($"/// <param name=\"right\">The second <see cref=\"{typeName}\"/> to compare.</param>");
        sb.AppendLine("/// <returns><see langword=\"true\"/> if <paramref name=\"left\"/> precedes <paramref name=\"right\"/>; otherwise, <see langword=\"false\"/>.</returns>");
        sb.AppendLine($"public static bool operator <({typeName} left, {typeName} right) => left.CompareTo(right) < 0;");
        sb.AppendLine("/// <summary>");
        sb.AppendLine($"/// Determines whether <paramref name=\"left\"/> is less than or equal to <paramref name=\"right\"/>.");
        sb.AppendLine("/// </summary>");
        sb.AppendLine($"/// <param name=\"left\">The first <see cref=\"{typeName}\"/> to compare.</param>");
        sb.AppendLine($"/// <param name=\"right\">The second <see cref=\"{typeName}\"/> to compare.</param>");
        sb.AppendLine("/// <returns><see langword=\"true\"/> if <paramref name=\"left\"/> precedes or equals <paramref name=\"right\"/>; otherwise, <see langword=\"false\"/>.</returns>");
        sb.AppendLine($"public static bool operator <=({typeName} left, {typeName} right) => left.CompareTo(right) <= 0;");
        sb.AppendLine("/// <summary>");
        sb.AppendLine($"/// Determines whether <paramref name=\"left\"/> is greater than <paramref name=\"right\"/>.");
        sb.AppendLine("/// </summary>");
        sb.AppendLine($"/// <param name=\"left\">The first <see cref=\"{typeName}\"/> to compare.</param>");
        sb.AppendLine($"/// <param name=\"right\">The second <see cref=\"{typeName}\"/> to compare.</param>");
        sb.AppendLine("/// <returns><see langword=\"true\"/> if <paramref name=\"left\"/> follows <paramref name=\"right\"/>; otherwise, <see langword=\"false\"/>.</returns>");
        sb.AppendLine($"public static bool operator >({typeName} left, {typeName} right) => left.CompareTo(right) > 0;");
        sb.AppendLine("/// <summary>");
        sb.AppendLine($"/// Determines whether <paramref name=\"left\"/> is greater than or equal to <paramref name=\"right\"/>.");
        sb.AppendLine("/// </summary>");
        sb.AppendLine($"/// <param name=\"left\">The first <see cref=\"{typeName}\"/> to compare.</param>");
        sb.AppendLine($"/// <param name=\"right\">The second <see cref=\"{typeName}\"/> to compare.</param>");
        sb.AppendLine("/// <returns><see langword=\"true\"/> if <paramref name=\"left\"/> follows or equals <paramref name=\"right\"/>; otherwise, <see langword=\"false\"/>.</returns>");
        sb.AppendLine($"public static bool operator >=({typeName} left, {typeName} right) => left.CompareTo(right) >= 0;");
        sb.AppendLine();
    }
}

