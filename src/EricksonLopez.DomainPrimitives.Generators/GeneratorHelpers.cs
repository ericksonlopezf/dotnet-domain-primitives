// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace EricksonLopez.DomainPrimitives.Generators;

internal static class GeneratorHelpers
{
    public static string ResolveSpecialType(ITypeSymbol type)
    {
        return type.SpecialType switch
        {
            SpecialType.System_String => "string",
            SpecialType.System_Int32 => "int",
            SpecialType.System_Int64 => "long",
            SpecialType.System_Int16 => "short",
            SpecialType.System_Byte => "byte",
            SpecialType.System_UInt32 => "uint",
            SpecialType.System_UInt64 => "ulong",
            SpecialType.System_UInt16 => "ushort",
            SpecialType.System_SByte => "sbyte",
            SpecialType.System_Single => "float",
            SpecialType.System_Double => "double",
            SpecialType.System_Decimal => "decimal",
            SpecialType.System_Boolean => "bool",
            SpecialType.System_Char => "char",
            SpecialType.System_Object => "object",
            _ => type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat).Replace("global::", "")
        };
    }

    public static Models.AssemblyDefaultsInfo ExtractAssemblyDefaults(Compilation compilation)
    {
        bool trim = false;
        bool notEmpty = false;
        int? maxLength = null;
        string? exceptionTypeFullName = null;

        foreach (var attr in compilation.Assembly.GetAttributes())
        {
            var attrClass = attr.AttributeClass;
            if (attrClass?.Name is "DomainPrimitivesDefaultsAttribute" or "DomainPrimitivesDefaults" &&
                attrClass.ContainingNamespace?.ToDisplayString().StartsWith("EricksonLopez.DomainPrimitives", StringComparison.Ordinal) == true)
            {
                foreach (var named in attr.NamedArguments)
                {
                    if (named.Key == "Trim" && named.Value.Value is bool t)
                        trim = t;
                    else if (named.Key == "NotEmpty" && named.Value.Value is bool ne)
                        notEmpty = ne;
                    else if (named.Key == "MaxLength" && named.Value.Value is int ml)
                        maxLength = ml;
                    else if (named.Key == "ExceptionType" && named.Value.Value is INamedTypeSymbol excType)
                        exceptionTypeFullName = excType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
                }
            }
        }

        return new Models.AssemblyDefaultsInfo(trim, notEmpty, maxLength, exceptionTypeFullName);
    }

    public static void GenerateJsonConverter(SourceBuilder sb, string typeName, string backingType, bool supportsUtf8Span = true, bool rejectsNull = false)
    {
        var cleanBacking = backingType.Replace("global::", "");

        sb.AppendLine("// ─── JSON Serialization ───────────────────────────────────────────────");
        sb.AppendLine();
        sb.AppendLine("/// <summary>");
        sb.AppendLine($"/// Provides a <c>System.Text.Json</c> converter for <see cref=\"{typeName}\"/>.");
        sb.AppendLine("/// </summary>");
        sb.AppendLine($"public sealed class {typeName}JsonConverter : global::System.Text.Json.Serialization.JsonConverter<{typeName}>");
        sb.OpenBrace();
        sb.AppendLine("/// <summary>");
        sb.AppendLine($"/// Reads and validates a <see cref=\"{typeName}\"/> instance from JSON.");
        sb.AppendLine("/// </summary>");
        sb.AppendLine("/// <param name=\"reader\">The <see cref=\"global::System.Text.Json.Utf8JsonReader\"/> to read from.</param>");
        sb.AppendLine("/// <param name=\"typeToConvert\">The target type to convert.</param>");
        sb.AppendLine("/// <param name=\"options\">The serializer options in effect.</param>");
        sb.AppendLine($"/// <returns>The deserialized <see cref=\"{typeName}\"/> value.</returns>");
        sb.AppendLine("/// <exception cref=\"global::System.Text.Json.JsonException\">The JSON token is invalid or fails domain validation.</exception>");
        sb.AppendLine($"public override {typeName} Read(ref global::System.Text.Json.Utf8JsonReader reader, global::System.Type typeToConvert, global::System.Text.Json.JsonSerializerOptions options)");
        sb.OpenBrace();
        if (rejectsNull)
        {
            sb.AppendLine($"if (reader.TokenType == global::System.Text.Json.JsonTokenType.Null) throw new global::System.Text.Json.JsonException($\"Cannot deserialize null into non-nullable domain primitive '{typeName}'.\");");
        }
        else
        {
            sb.AppendLine("if (reader.TokenType == global::System.Text.Json.JsonTokenType.Null) return default;");
        }
        sb.AppendLine();

        if (cleanBacking is "string" or "System.String")
        {
            sb.AppendLine($"if (reader.TokenType != global::System.Text.Json.JsonTokenType.String) throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: expected string.\");");
            if (supportsUtf8Span)
            {
                sb.AppendLine("#if NET8_0_OR_GREATER");
                sb.AppendLine("// Hot path: zero-allocation via ValueSpan (only fires when HasValueSequence=false and !ValueIsEscaped).");
                sb.AppendLine("if (!reader.HasValueSequence && !reader.ValueIsEscaped)");
                sb.OpenBrace();
                sb.AppendLine($"if ({typeName}.TryParse(reader.ValueSpan, null, out var spanResult)) return spanResult;");
                sb.AppendLine($"throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: unable to parse value.\");");
                sb.CloseBrace();
                sb.AppendLine("// Fallback: value contains escape sequences or spans multiple segments.");
                sb.AppendLine("var stringValue = reader.GetString();");
                if (rejectsNull)
                {
                    sb.AppendLine($"if (stringValue is null) throw new global::System.Text.Json.JsonException($\"Cannot deserialize null into non-nullable domain primitive '{typeName}'.\");");
                }
                else
                {
                    sb.AppendLine("if (stringValue is null) return default;");
                }
                sb.AppendLine($"if ({typeName}.TryCreate(stringValue, out var result, out var err)) return result;");
                sb.AppendLine($"throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: {{err.Message}}\");");
                sb.AppendLine("#else");
                sb.AppendLine("var stringValue = reader.GetString();");
                if (rejectsNull)
                {
                    sb.AppendLine($"if (stringValue is null) throw new global::System.Text.Json.JsonException($\"Cannot deserialize null into non-nullable domain primitive '{typeName}'.\");");
                }
                else
                {
                    sb.AppendLine("if (stringValue is null) return default;");
                }
                sb.AppendLine($"if ({typeName}.TryCreate(stringValue, out var result, out var err)) return result;");
                sb.AppendLine($"throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: {{err.Message}}\");");
                sb.AppendLine("#endif");
            }
            else
            {
                sb.AppendLine("var stringValue = reader.GetString();");
                if (rejectsNull)
                {
                    sb.AppendLine($"if (stringValue is null) throw new global::System.Text.Json.JsonException($\"Cannot deserialize null into non-nullable domain primitive '{typeName}'.\");");
                }
                else
                {
                    sb.AppendLine("if (stringValue is null) return default;");
                }
                sb.AppendLine($"if ({typeName}.TryCreate(stringValue, out var result, out var err)) return result;");
                sb.AppendLine($"throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: {{err.Message}}\");");
            }
        }
        else if (cleanBacking is "int" or "System.Int32")
        {
            sb.AppendLine($"if (!reader.TryGetInt32(out var value)) throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: expected int.\");");
            sb.AppendLine($"if ({typeName}.TryCreate(value, out var result, out var err)) return result;");
            sb.AppendLine($"throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: {{err.Message}}\");");
        }
        else if (cleanBacking is "long" or "System.Int64")
        {
            sb.AppendLine($"if (!reader.TryGetInt64(out var value)) throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: expected long.\");");
            sb.AppendLine($"if ({typeName}.TryCreate(value, out var result, out var err)) return result;");
            sb.AppendLine($"throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: {{err.Message}}\");");
        }
        else if (cleanBacking is "short" or "System.Int16")
        {
            sb.AppendLine($"if (!reader.TryGetInt16(out var value)) throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: expected short.\");");
            sb.AppendLine($"if ({typeName}.TryCreate(value, out var result, out var err)) return result;");
            sb.AppendLine($"throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: {{err.Message}}\");");
        }
        else if (cleanBacking is "ushort" or "System.UInt16")
        {
            sb.AppendLine($"if (!reader.TryGetUInt16(out var value)) throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: expected ushort.\");");
            sb.AppendLine($"if ({typeName}.TryCreate(value, out var result, out var err)) return result;");
            sb.AppendLine($"throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: {{err.Message}}\");");
        }
        else if (cleanBacking is "byte" or "System.Byte")
        {
            sb.AppendLine($"if (!reader.TryGetByte(out var value)) throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: expected byte.\");");
            sb.AppendLine($"if ({typeName}.TryCreate(value, out var result, out var err)) return result;");
            sb.AppendLine($"throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: {{err.Message}}\");");
        }
        else if (cleanBacking is "sbyte" or "System.SByte")
        {
            sb.AppendLine($"if (!reader.TryGetSByte(out var value)) throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: expected sbyte.\");");
            sb.AppendLine($"if ({typeName}.TryCreate(value, out var result, out var err)) return result;");
            sb.AppendLine($"throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: {{err.Message}}\");");
        }
        else if (cleanBacking is "uint" or "System.UInt32")
        {
            sb.AppendLine($"if (!reader.TryGetUInt32(out var value)) throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: expected uint.\");");
            sb.AppendLine($"if ({typeName}.TryCreate(value, out var result, out var err)) return result;");
            sb.AppendLine($"throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: {{err.Message}}\");");
        }
        else if (cleanBacking is "ulong" or "System.UInt64")
        {
            sb.AppendLine($"if (!reader.TryGetUInt64(out var value)) throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: expected ulong.\");");
            sb.AppendLine($"if ({typeName}.TryCreate(value, out var result, out var err)) return result;");
            sb.AppendLine($"throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: {{err.Message}}\");");
        }
        else if (cleanBacking is "float" or "System.Single")
        {
            sb.AppendLine($"if (!reader.TryGetSingle(out var value)) throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: expected float.\");");
            sb.AppendLine($"if ({typeName}.TryCreate(value, out var result, out var err)) return result;");
            sb.AppendLine($"throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: {{err.Message}}\");");
        }
        else if (cleanBacking is "double" or "System.Double")
        {
            sb.AppendLine($"if (!reader.TryGetDouble(out var value)) throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: expected double.\");");
            sb.AppendLine($"if ({typeName}.TryCreate(value, out var result, out var err)) return result;");
            sb.AppendLine($"throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: {{err.Message}}\");");
        }
        else if (cleanBacking is "decimal" or "System.Decimal")
        {
            sb.AppendLine($"if (!reader.TryGetDecimal(out var value)) throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: expected decimal.\");");
            sb.AppendLine($"if ({typeName}.TryCreate(value, out var result, out var err)) return result;");
            sb.AppendLine($"throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: {{err.Message}}\");");
        }
        else if (cleanBacking is "Half" or "System.Half")
        {
            sb.AppendLine($"if (!reader.TryGetSingle(out var rawFloat)) throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: expected Half number.\");");
            sb.AppendLine("var value = (global::System.Half)rawFloat;");
            sb.AppendLine($"if ({typeName}.TryCreate(value, out var result, out var err)) return result;");
            sb.AppendLine($"throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: {{err.Message}}\");");
        }
        else if (cleanBacking is "nint" or "System.IntPtr")
        {
            sb.AppendLine($"if (!reader.TryGetInt64(out var rawLong)) throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: expected nint.\");");
            sb.AppendLine($"nint value; try {{ value = checked((nint)rawLong); }} catch (global::System.OverflowException) {{ throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: value out of nint range.\"); }}");
            sb.AppendLine($"if ({typeName}.TryCreate(value, out var result, out var err)) return result;");
            sb.AppendLine($"throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: {{err.Message}}\");");
        }
        else if (cleanBacking is "nuint" or "System.UIntPtr")
        {
            sb.AppendLine($"if (!reader.TryGetUInt64(out var rawULong)) throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: expected nuint.\");");
            sb.AppendLine($"nuint value; try {{ value = checked((nuint)rawULong); }} catch (global::System.OverflowException) {{ throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: value out of nuint range.\"); }}");
            sb.AppendLine($"if ({typeName}.TryCreate(value, out var result, out var err)) return result;");
            sb.AppendLine($"throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: {{err.Message}}\");");
        }
        else if (cleanBacking is "bool" or "System.Boolean")
        {
            sb.AppendLine($"if (reader.TokenType is not global::System.Text.Json.JsonTokenType.True and not global::System.Text.Json.JsonTokenType.False) throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: expected boolean.\");");
            sb.AppendLine("var value = reader.GetBoolean();");
            sb.AppendLine($"if ({typeName}.TryCreate(value, out var result, out var err)) return result;");
            sb.AppendLine($"throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: {{err.Message}}\");");
        }
        else if (cleanBacking is "char" or "System.Char")
        {
            sb.AppendLine($"if (reader.TokenType != global::System.Text.Json.JsonTokenType.String) throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: expected single-character string.\");");
            sb.AppendLine("var charStr = reader.GetString();");
            sb.AppendLine($"if (charStr is null || charStr.Length != 1) throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: expected single-character string.\");");
            sb.AppendLine($"if ({typeName}.TryCreate(charStr[0], out var result, out var err)) return result;");
            sb.AppendLine($"throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: {{err.Message}}\");");
        }
        else if (cleanBacking is "Guid" or "System.Guid")
        {
            sb.AppendLine($"if (!reader.TryGetGuid(out var value)) throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: expected Guid.\");");
            sb.AppendLine($"if ({typeName}.TryCreate(value, out var result, out var err)) return result;");
            sb.AppendLine($"throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: {{err.Message}}\");");
        }
        else if (cleanBacking is "DateTime" or "System.DateTime")
        {
            sb.AppendLine($"if (!reader.TryGetDateTime(out var value)) throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: expected DateTime.\");");
            sb.AppendLine($"if ({typeName}.TryCreate(value, out var result, out var err)) return result;");
            sb.AppendLine($"throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: {{err.Message}}\");");
        }
        else if (cleanBacking is "DateTimeOffset" or "System.DateTimeOffset")
        {
            sb.AppendLine($"if (!reader.TryGetDateTimeOffset(out var value)) throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: expected DateTimeOffset.\");");
            sb.AppendLine($"if ({typeName}.TryCreate(value, out var result, out var err)) return result;");
            sb.AppendLine($"throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: {{err.Message}}\");");
        }
        else if (cleanBacking is "DateOnly" or "System.DateOnly")
        {
            sb.AppendLine("#if NET8_0_OR_GREATER");
            sb.AppendLine($"if (reader.TokenType != global::System.Text.Json.JsonTokenType.String) throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: expected valid DateOnly ISO-8601 string.\");");
            sb.AppendLine("var stringValue = reader.GetString();");
            sb.AppendLine($"if (stringValue is null || !global::System.DateOnly.TryParse(stringValue, global::System.Globalization.CultureInfo.InvariantCulture, global::System.Globalization.DateTimeStyles.None, out var value)) throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: expected valid DateOnly ISO-8601 string.\");");
            sb.AppendLine($"if ({typeName}.TryCreate(value, out var result, out var err)) return result;");
            sb.AppendLine($"throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: {{err.Message}}\");");
            sb.AppendLine("#else");
            sb.AppendLine("var stringValue = reader.GetString();");
            sb.AppendLine($"if (stringValue is null || !{typeName}.TryParse(stringValue, global::System.Globalization.CultureInfo.InvariantCulture, out var parsedResult)) throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: expected valid DateOnly ISO-8601 string.\");");
            sb.AppendLine("return parsedResult;");
            sb.AppendLine("#endif");
        }
        else if (cleanBacking is "TimeOnly" or "System.TimeOnly")
        {
            sb.AppendLine("#if NET8_0_OR_GREATER");
            sb.AppendLine($"if (reader.TokenType != global::System.Text.Json.JsonTokenType.String) throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: expected valid TimeOnly ISO-8601 string.\");");
            sb.AppendLine("var stringValue = reader.GetString();");
            sb.AppendLine($"if (stringValue is null || !global::System.TimeOnly.TryParse(stringValue, global::System.Globalization.CultureInfo.InvariantCulture, global::System.Globalization.DateTimeStyles.None, out var value)) throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: expected valid TimeOnly ISO-8601 string.\");");
            sb.AppendLine($"if ({typeName}.TryCreate(value, out var result, out var err)) return result;");
            sb.AppendLine($"throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: {{err.Message}}\");");
            sb.AppendLine("#else");
            sb.AppendLine("var stringValue = reader.GetString();");
            sb.AppendLine($"if (stringValue is null || !{typeName}.TryParse(stringValue, global::System.Globalization.CultureInfo.InvariantCulture, out var parsedResult)) throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: expected valid TimeOnly ISO-8601 string.\");");
            sb.AppendLine("return parsedResult;");
            sb.AppendLine("#endif");
        }
        else
        {
            sb.AppendLine($"if (reader.TokenType != global::System.Text.Json.JsonTokenType.String) throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: expected string representation.\");");
            sb.AppendLine("var stringValue = reader.GetString();");
            sb.AppendLine($"if (stringValue is not null && {typeName}.TryParse(stringValue, global::System.Globalization.CultureInfo.InvariantCulture, out var parsedResult)) return parsedResult;");
            sb.AppendLine($"throw new global::System.Text.Json.JsonException($\"Invalid {typeName}: unable to parse value.\");");
        }

        sb.CloseBrace();
        sb.AppendLine();

        sb.AppendLine("/// <summary>");
        sb.AppendLine($"/// Writes the JSON representation of <paramref name=\"value\"/> to <paramref name=\"writer\"/>, or writes JSON <c>null</c> when <c>IsDefault</c> is <see langword=\"true\"/>.");
        sb.AppendLine("/// </summary>");
        sb.AppendLine("/// <param name=\"writer\">The <see cref=\"global::System.Text.Json.Utf8JsonWriter\"/> to write to.</param>");
        sb.AppendLine($"/// <param name=\"value\">The <see cref=\"{typeName}\"/> value to serialize.</param>");
        sb.AppendLine("/// <param name=\"options\">The serializer options in effect.</param>");
        sb.AppendLine($"public override void Write(global::System.Text.Json.Utf8JsonWriter writer, {typeName} value, global::System.Text.Json.JsonSerializerOptions options)");
        sb.OpenBrace();
        sb.AppendLine("if (value.IsDefault)");
        sb.OpenBrace();
        sb.AppendLine("writer.WriteNullValue();");
        sb.AppendLine("return;");
        sb.CloseBrace();
        if (cleanBacking is "string" or "System.String")
        {
            sb.AppendLine("writer.WriteStringValue(value.Value);");
        }
        else if (cleanBacking is "Guid" or "System.Guid")
        {
            sb.AppendLine("#if NET8_0_OR_GREATER");
            sb.AppendLine("writer.WriteStringValue(value.Value);");
            sb.AppendLine("#else");
            sb.AppendLine("writer.WriteStringValue(value.Value.ToString(\"D\"));");
            sb.AppendLine("#endif");
        }
        else if (cleanBacking is "DateTime" or "System.DateTime"
            or "DateTimeOffset" or "System.DateTimeOffset")
        {
            sb.AppendLine("writer.WriteStringValue(value.Value);");
        }
        else if (cleanBacking is "DateOnly" or "System.DateOnly"
            or "TimeOnly" or "System.TimeOnly")
        {
            sb.AppendLine("writer.WriteStringValue(value.Value.ToString(\"O\", global::System.Globalization.CultureInfo.InvariantCulture));");
        }
        else if (cleanBacking is "int" or "System.Int32"
            or "long" or "System.Int64"
            or "decimal" or "System.Decimal"
            or "float" or "System.Single"
            or "double" or "System.Double"
            or "byte" or "System.Byte"
            or "sbyte" or "System.SByte"
            or "short" or "System.Int16"
            or "ushort" or "System.UInt16"
            or "uint" or "System.UInt32"
            or "ulong" or "System.UInt64")
        {
            sb.AppendLine("writer.WriteNumberValue(value.Value);");
        }
        else if (cleanBacking is "Half" or "System.Half")
        {
            sb.AppendLine("writer.WriteNumberValue((float)value.Value);");
        }
        else if (cleanBacking is "nint" or "System.IntPtr")
        {
            sb.AppendLine("writer.WriteNumberValue((long)value.Value);");
        }
        else if (cleanBacking is "nuint" or "System.UIntPtr")
        {
            sb.AppendLine("writer.WriteNumberValue((ulong)value.Value);");
        }
        else if (cleanBacking is "bool" or "System.Boolean")
        {
            sb.AppendLine("writer.WriteBooleanValue(value.Value);");
        }
        else if (cleanBacking is "char" or "System.Char")
        {
            sb.AppendLine("writer.WriteStringValue(value.Value.ToString());");
        }
        else
        {
            sb.AppendLine("writer.WriteStringValue(value.ToString());");
        }
        sb.CloseBrace();
        sb.AppendLine();

        sb.AppendLine("/// <summary>");
        sb.AppendLine($"/// Reads and validates a <see cref=\"{typeName}\"/> dictionary key from a JSON property name token.");
        sb.AppendLine("/// </summary>");
        sb.AppendLine("/// <param name=\"reader\">The <see cref=\"global::System.Text.Json.Utf8JsonReader\"/> positioned at the property name.</param>");
        sb.AppendLine("/// <param name=\"typeToConvert\">The target type to convert.</param>");
        sb.AppendLine("/// <param name=\"options\">The serializer options in effect.</param>");
        sb.AppendLine($"/// <returns>The parsed <see cref=\"{typeName}\"/> key.</returns>");
        sb.AppendLine("/// <exception cref=\"global::System.Text.Json.JsonException\">The property name cannot be parsed into a valid instance.</exception>");
        sb.AppendLine($"public override {typeName} ReadAsPropertyName(ref global::System.Text.Json.Utf8JsonReader reader, global::System.Type typeToConvert, global::System.Text.Json.JsonSerializerOptions options)");
        sb.OpenBrace();
        sb.AppendLine("var key = reader.GetString();");
        sb.AppendLine($"if (key is not null && {typeName}.TryParse(key, global::System.Globalization.CultureInfo.InvariantCulture, out var result)) return result;");
        sb.AppendLine($"throw new global::System.Text.Json.JsonException(\"Invalid {typeName} property name.\");");
        sb.CloseBrace();
        sb.AppendLine();

        sb.AppendLine("/// <summary>");
        sb.AppendLine($"/// Writes <paramref name=\"value\"/> as a JSON object property name.");
        sb.AppendLine("/// </summary>");
        sb.AppendLine("/// <param name=\"writer\">The <see cref=\"global::System.Text.Json.Utf8JsonWriter\"/> to write to.</param>");
        sb.AppendLine($"/// <param name=\"value\">The <see cref=\"{typeName}\"/> key to write.</param>");
        sb.AppendLine("/// <param name=\"options\">The serializer options in effect.</param>");
        sb.AppendLine("/// <exception cref=\"global::System.Text.Json.JsonException\"><paramref name=\"value\"/> is the uninitialized <see langword=\"default\"/> value.</exception>");
        sb.AppendLine($"public override void WriteAsPropertyName(global::System.Text.Json.Utf8JsonWriter writer, {typeName} value, global::System.Text.Json.JsonSerializerOptions options)");
        sb.OpenBrace();
        sb.AppendLine($"if (value.IsDefault) throw new global::System.Text.Json.JsonException(\"Cannot serialize default '{typeName}' as a JSON property name.\");");
        if (!supportsUtf8Span)
        {
            sb.AppendLine("writer.WritePropertyName(value.ToString());");
        }
        else if (cleanBacking is "string" or "System.String")
        {
            sb.AppendLine("writer.WritePropertyName(value.Value);");
        }
        else if (cleanBacking is "Guid" or "System.Guid")
        {
            sb.AppendLine("writer.WritePropertyName(value.Value.ToString(\"D\"));");
        }
        else if (cleanBacking is "DateOnly" or "System.DateOnly"
            or "TimeOnly" or "System.TimeOnly"
            or "DateTime" or "System.DateTime"
            or "DateTimeOffset" or "System.DateTimeOffset")
        {
            sb.AppendLine("writer.WritePropertyName(value.ToString(\"O\", global::System.Globalization.CultureInfo.InvariantCulture));");
        }
        else if (cleanBacking is "bool" or "System.Boolean")
        {
            sb.AppendLine("writer.WritePropertyName(value.Value ? \"true\" : \"false\");");
        }
        else if (cleanBacking is "char" or "System.Char")
        {
            sb.AppendLine("writer.WritePropertyName(value.Value.ToString());");
        }
        else
        {
            sb.AppendLine("writer.WritePropertyName(value.ToString(null, global::System.Globalization.CultureInfo.InvariantCulture));");
        }
        sb.CloseBrace();

        sb.CloseBrace();
        sb.AppendLine();
    }
}



