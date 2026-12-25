// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using EricksonLopez.DomainPrimitives.Generators.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace EricksonLopez.DomainPrimitives.Generators;

/// <summary>
/// Incremental source generator for <c>[StrongId&lt;T&gt;]</c> domain primitives.
/// </summary>
/// <remarks>
/// Generates a complete strong ID implementation including:
/// factory methods, parsing, formatting, comparison, operators, and interface implementations.
/// </remarks>
[Generator(LanguageNames.CSharp)]
internal sealed class StrongIdGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var provider = context.SyntaxProvider
            .ForAttributeWithMetadataName(
                EricksonLopez.DomainPrimitives.Generators.Shared.GeneratorShared.StrongIdFqn,
                predicate: static (node, ct) => EricksonLopez.DomainPrimitives.Generators.Shared.GeneratorShared.IsReadonlyRecordStruct(node, ct),
                transform: static (ctx, ct) => ExtractTypeInfo(ctx.SemanticModel, (RecordDeclarationSyntax)ctx.TargetNode, ct))
            .Where(static info => info is not null)
            .Select(static (info, _) => info!);

        context.RegisterSourceOutput(provider, static (spc, info) =>
        {
            var source = GenerateStrongId(info);
            var hintName = EricksonLopez.DomainPrimitives.Internal.GeneratorSharedCatalog.BuildHintName(info.Namespace, info.ContainingTypes.Values, info.TypeName);
            spc.AddSource(hintName, source);
        });
    }

    internal static StrongIdTypeInfo? ExtractTypeInfo(
        SemanticModel semanticModel,
        RecordDeclarationSyntax recordSyntax,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var typeSymbol = (INamedTypeSymbol)semanticModel.GetDeclaredSymbol(recordSyntax, ct)!;

        // Find the StrongIdAttribute<T> and any CustomValidatorAttribute<T>
        AttributeData? strongIdAttr = null;
        var customValidators = ImmutableArray.CreateBuilder<string>();

        foreach (var attr in typeSymbol.GetAttributes())
        {
            if (strongIdAttr is null &&
                attr.AttributeClass is INamedTypeSymbol attrClass &&
                attrClass.Name == "StrongIdAttribute" &&
                attrClass.TypeArguments.Length == 1)
            {
                strongIdAttr = attr;
            }

            var attrNs = attr.AttributeClass?.ContainingNamespace?.ToDisplayString();
            if (attrNs is not null && attrNs.StartsWith("EricksonLopez.DomainPrimitives", StringComparison.Ordinal))
            {
                if (attr.AttributeClass is { IsGenericType: true } customAc &&
                    customAc.OriginalDefinition.Name == "CustomValidatorAttribute")
                {
                    if (customAc.TypeArguments.Length > 0)
                    {
                        customValidators.Add(customAc.TypeArguments[0].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat));
                    }
                }
            }
        }

        if (strongIdAttr?.AttributeClass is not { TypeArguments.Length: 1 } attrType)
            return null;

        var backingType = attrType.TypeArguments[0];

        // Validate and resolve backing type using GeneratorHelpers
        string? backingFullName = GeneratorHelpers.ResolveSpecialType(backingType);

        if (backingFullName != "int" && backingFullName != "long" && backingFullName != "string" && backingFullName != "Guid" && backingFullName != "System.Guid")
            return null;

        // Extract containing types for nested type support
        var containingList = EricksonLopez.DomainPrimitives.Internal.GeneratorSharedCatalog.ExtractContainingTypeDeclarations(typeSymbol);

        // rfc-0002: RejectEmpty defaults to true (matching StrongIdAttribute.RejectEmpty = true).
        // We only override if the user explicitly sets RejectEmpty = false.
        bool rejectEmpty = true;
        int uuidVersion = 4;
        if (strongIdAttr != null)
        {
            foreach (var named in strongIdAttr.NamedArguments)
            {
                if (named.Key == "RejectEmpty" && named.Value.Value is bool b)
                    rejectEmpty = b;
                else if (named.Key == "UuidVersion" && named.Value.Value is int uv)
                    uuidVersion = uv;
            }
        }

        var defaults = GeneratorHelpers.ExtractAssemblyDefaults(semanticModel.Compilation);

        return new StrongIdTypeInfo(
            Namespace: typeSymbol.ContainingNamespace.IsGlobalNamespace ? string.Empty : typeSymbol.ContainingNamespace.ToDisplayString(),
            TypeName: typeSymbol.Name,
            BackingTypeName: backingType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
            BackingTypeFullName: backingFullName,
            Accessibility: typeSymbol.DeclaredAccessibility switch
            {
                Accessibility.Internal => "internal",
                Accessibility.Protected => "protected",
                Accessibility.Private => "private",
                Accessibility.ProtectedOrInternal => "protected internal",
                Accessibility.ProtectedAndInternal => "private protected",
                _ => "public"
            },
            ContainingTypes: new EquatableArray<string>(containingList),
            RejectEmpty: rejectEmpty,
            CustomExceptionType: defaults.ExceptionTypeFullName,
            CustomValidators: new EquatableArray<string>(customValidators.ToImmutable()),
            UuidVersion: uuidVersion);
    }

    internal static string GenerateStrongId(StrongIdTypeInfo info)
    {
        var sb = new SourceBuilder();

        var backingType = info.IsGuidBacked ? "global::System.Guid" : info.BackingTypeName;

        sb.AppendLine("// <auto-generated />");
        sb.AppendLine("#nullable enable");
        sb.AppendLine();

        if (!string.IsNullOrEmpty(info.Namespace))
        {
            sb.AppendLine($"namespace {info.Namespace};");
            sb.AppendLine();
        }

        foreach (var containing in info.ContainingTypes.Values)
        {
            sb.AppendLine(EricksonLopez.DomainPrimitives.Internal.GeneratorSharedCatalog.FormatContainingDeclarationLine(containing));
            sb.OpenBrace();
        }

        // Generate type declaration
        sb.AppendLine("[global::System.CodeDom.Compiler.GeneratedCode(\"EricksonLopez.DomainPrimitives.Generators\", \"4.0.0\")]");
        sb.AppendLine($"[global::System.Text.Json.Serialization.JsonConverter(typeof({info.TypeName}JsonConverter))]");
        sb.AppendLine($"[global::System.ComponentModel.TypeConverter(typeof({info.TypeName}TypeConverter))]");
        sb.AppendLine($"[global::System.Diagnostics.DebuggerDisplay(\"{{{info.TypeName}}}({{IsDefault ? \\\"<default>\\\" : _value}})\")]");
        sb.AppendLine($"[global::System.Diagnostics.DebuggerTypeProxy(typeof({info.TypeName}DebugView))]");
        sb.AppendLine($"[global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Auto)]");
        sb.AppendLine($"{info.Accessibility} readonly partial record struct {info.TypeName} :");
        sb.IncreaseIndent();
        sb.AppendLine($"global::EricksonLopez.DomainPrimitives.IStrongId<{info.TypeName}, {backingType}>,");
        if (info.IsGuidBacked)
        {
            sb.AppendLine($"global::EricksonLopez.DomainPrimitives.IGuidStrongId<{info.TypeName}>,");
        }
        sb.AppendLine($"global::System.IParsable<{info.TypeName}>,");
        sb.AppendLine($"global::System.ISpanParsable<{info.TypeName}>,");
        sb.AppendLine("#if NET8_0_OR_GREATER");
        sb.AppendLine($"global::System.IUtf8SpanParsable<{info.TypeName}>,");
        sb.AppendLine("#endif");
        sb.AppendLine("global::System.IFormattable,");
        sb.AppendLine("global::System.ISpanFormattable,");
        sb.AppendLine("#if NET8_0_OR_GREATER");
        sb.AppendLine("global::System.IUtf8SpanFormattable,");
        sb.AppendLine("#endif");
        sb.AppendLine($"global::System.IComparable<{info.TypeName}>,");
        sb.AppendLine("global::System.IComparable,");

        // Generic math comparison operators
        sb.AppendLine($"global::System.Numerics.IEqualityOperators<{info.TypeName}, {info.TypeName}, bool>,");
        sb.AppendLine($"global::System.Numerics.IComparisonOperators<{info.TypeName}, {info.TypeName}, bool>");
        sb.DecreaseIndent();
        sb.OpenBrace();

        sb.AppendLine($"private readonly {backingType} _value;");
        if (!info.RejectEmpty && !info.IsStringBacked)
        {
            sb.AppendLine("private readonly bool _isInitialized;");
        }
        sb.AppendLine();

        sb.AppendLine("/// <summary>Gets a value indicating whether this instance represents the uninitialized <see langword=\"default\"/> or empty identifier.</summary>");
        if (!info.RejectEmpty)
        {
            if (info.IsStringBacked)
                sb.AppendLine("public bool IsDefault => _value is null;");
            else
                sb.AppendLine("public bool IsDefault => !_isInitialized;");
        }
        else if (info.IsGuidBacked)
            sb.AppendLine("public bool IsDefault => _value == global::System.Guid.Empty;");
        else if (info.IsStringBacked)
            sb.AppendLine("public bool IsDefault => string.IsNullOrEmpty(_value);");
        else
            sb.AppendLine("public bool IsDefault => _value == default;");
        sb.AppendLine();
        sb.AppendLine($"/// <summary>Gets the underlying validated <c>{backingType.Replace("global::", "")}</c> identifier value.</summary>");
        if (info.RejectEmpty)
            sb.AppendLine("/// <exception cref=\"global::System.InvalidOperationException\">The instance is the uninitialized <see langword=\"default\"/> value.</exception>");
        sb.AppendLine("public " + backingType + " Value");
        sb.OpenBrace();
        sb.AppendLine("[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]");
        sb.AppendLine("get");
        sb.OpenBrace();
        if (info.RejectEmpty)
        {
            sb.AppendLine($"if (IsDefault) throw new global::System.InvalidOperationException($\"Value accessed on a default instance of {info.TypeName}. Check IsDefault before accessing Value.\");");
        }
        sb.AppendLine("return _value;");
        sb.CloseBrace();
        sb.CloseBrace();
        sb.AppendLine();

        sb.AppendLine("/// <inheritdoc/>");
        sb.AppendLine($"public static string PrimitiveName => \"{info.TypeName}\";");
        sb.AppendLine();

        // Error Constants
        sb.AppendLine($"/// <summary>Defines canonical validation error codes for <see cref=\"{info.TypeName}\"/>.</summary>");
        sb.AppendLine("public static class Errors");
        sb.OpenBrace();
        sb.AppendLine("/// <summary>Error code emitted when the input identifier is <see langword=\"null\"/>.</summary>");
        sb.AppendLine("public const string NullInput = \"NULL_INPUT\";");
        sb.AppendLine("/// <summary>Error code emitted when the input identifier is empty or whitespace-only.</summary>");
        sb.AppendLine("public const string Empty = \"EMPTY\";");
        sb.AppendLine("/// <summary>Error code emitted when the input identifier fails format validation.</summary>");
        sb.AppendLine("public const string Format = \"FORMAT\";");
        sb.CloseBrace();
        sb.AppendLine();

        sb.AppendLine($"private {info.TypeName}({backingType} value)");
        sb.OpenBrace();
        sb.AppendLine("_value = value;");
        if (!info.RejectEmpty && !info.IsStringBacked)
        {
            sb.AppendLine("_isInitialized = true;");
        }
        sb.CloseBrace();
        sb.AppendLine();

        GenerateFactoryMethods(sb, info);

        GenerateParsing(sb, info);

        GenerateFormatting(sb, info);

        GenerateOperators(sb, info);

        EricksonLopez.DomainPrimitives.Generators.Shared.ComparisonTemplate.GenerateComparison(sb, info.TypeName, info.IsStringBacked);
        EricksonLopez.DomainPrimitives.Generators.Shared.TypeConverterTemplate.GenerateTypeConverter(sb, info.TypeName, backingType);

        sb.AppendLine($"private sealed class {info.TypeName}DebugView");
        sb.OpenBrace();
        sb.AppendLine($"private readonly {info.TypeName} _t;");
        sb.AppendLine($"public {info.TypeName}DebugView({info.TypeName} t) => _t = t;");
        sb.AppendLine("public string Value => _t.IsDefault ? \"default\" : _t.Value.ToString();");
        sb.CloseBrace();

        GeneratorHelpers.GenerateJsonConverter(sb, info.TypeName, backingType, rejectsNull: info.RejectEmpty);
        sb.CloseBrace(); // close type

        foreach (var _ in info.ContainingTypes.Values)
        {
            sb.CloseBrace();
        }

        return sb.ToString();
    }

    private static void GenerateFactoryMethods(SourceBuilder sb, StrongIdTypeInfo info)
    {
        var backingType = info.IsGuidBacked ? "global::System.Guid" : info.BackingTypeName;

        sb.AppendLine("// ─── Factory Methods ─────────────────────────────────────────────");
        sb.AppendLine();

        // Parameterless Create() — emitted strictly on Guid-backed StrongIds (IGuidStrongId<TSelf>)
        if (info.IsGuidBacked)
        {
            if (info.UuidVersion == 7)
            {
                sb.AppendLine($"/// <summary>Creates a new, time-ordered RFC 9562 Version 7 <see cref=\"{info.TypeName}\"/> identifier.</summary>");
                sb.AppendLine($"/// <returns>A new <see cref=\"{info.TypeName}\"/> wrapping a freshly generated Version 7 <see cref=\"global::System.Guid\"/>.</returns>");
                sb.AppendLine("[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]");
                sb.AppendLine($"public static {info.TypeName} Create()");
                sb.OpenBrace();
                sb.AppendLine("#if NET9_0_OR_GREATER");
                sb.AppendLine("return Create(global::System.Guid.CreateVersion7());");
                sb.AppendLine("#else");
                sb.AppendLine("return Create(global::System.DateTimeOffset.UtcNow);");
                sb.AppendLine("#endif");
                sb.CloseBrace();
                sb.AppendLine();

                sb.AppendLine($"/// <summary>Creates a new, time-ordered RFC 9562 Version 7 <see cref=\"{info.TypeName}\"/> identifier using <paramref name=\"timestamp\"/>.</summary>");
                sb.AppendLine("/// <param name=\"timestamp\">The UTC timestamp embedded in the 48-bit millisecond prefix of the Version 7 UUID.</param>");
                sb.AppendLine($"/// <returns>A new <see cref=\"{info.TypeName}\"/> wrapping the generated Version 7 <see cref=\"global::System.Guid\"/>.</returns>");
                sb.AppendLine("/// <exception cref=\"global::System.ArgumentOutOfRangeException\"><paramref name=\"timestamp\"/> precedes the Unix epoch or exceeds the 48-bit millisecond range.</exception>");
                sb.AppendLine("[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]");
                sb.AppendLine($"public static {info.TypeName} Create(global::System.DateTimeOffset timestamp)");
                sb.OpenBrace();
                sb.AppendLine("#if NET9_0_OR_GREATER");
                sb.AppendLine("return Create(global::System.Guid.CreateVersion7(timestamp));");
                sb.AppendLine("#else");
                sb.AppendLine("long unixMs = timestamp.ToUnixTimeMilliseconds();");
                sb.AppendLine("if ((ulong)unixMs > 0x0000_FFFF_FFFF_FFFFUL)");
                sb.IncreaseIndent();
                sb.AppendLine("throw new global::System.ArgumentOutOfRangeException(nameof(timestamp), \"Timestamp must be between 1970-01-01T00:00:00Z and the 48-bit RFC 9562 millisecond limit.\");");
                sb.DecreaseIndent();
                sb.AppendLine("global::System.Span<byte> bytes = stackalloc byte[16];");
                sb.AppendLine("global::System.Security.Cryptography.RandomNumberGenerator.Fill(bytes);");
                sb.AppendLine("int a = (int)(unixMs >> 16);");
                sb.AppendLine("short b = (short)unixMs;");
                sb.AppendLine("short c = (short)(((bytes[6] & 0x0F) | 0x70) << 8 | bytes[7]);");
                sb.AppendLine("byte d = (byte)((bytes[8] & 0x3F) | 0x80);");
                sb.AppendLine("return Create(new global::System.Guid(a, b, c, d, bytes[9], bytes[10], bytes[11], bytes[12], bytes[13], bytes[14], bytes[15]));");
                sb.AppendLine("#endif");
                sb.CloseBrace();
                sb.AppendLine();
            }
            else
            {
                sb.AppendLine($"/// <summary>Creates a new, unique <see cref=\"{info.TypeName}\"/> identifier wrapping a newly generated RFC 9562 Version 4 <see cref=\"global::System.Guid\"/>.</summary>");
                sb.AppendLine($"/// <returns>A new <see cref=\"{info.TypeName}\"/> instance.</returns>");
                sb.AppendLine("[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]");
                sb.AppendLine($"public static {info.TypeName} Create() => Create(global::System.Guid.NewGuid());");
                sb.AppendLine();
            }
        }

        bool hasValidation = info.RejectEmpty || info.CustomValidators.Length > 0 || info.IsStringBacked;

        // TryValidate
        if (hasValidation)
        {
            sb.AppendLine("[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]");
            sb.AppendLine($"private static global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError TryValidate({backingType} value)");
            sb.OpenBrace();
            if (info.IsStringBacked)
            {
                sb.AppendLine("if (value.Length > 4096)");
                sb.IncreaseIndent();
                sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"LENGTH\", $\"{info.TypeName} must be at most 4096 character(s) (security limit). Got {{value.Length}}.\");");
                sb.DecreaseIndent();
            }
            if (info.RejectEmpty)
            {
                if (info.IsGuidBacked)
                    sb.AppendLine("if (value == global::System.Guid.Empty)");
                else if (info.IsStringBacked)
                    sb.AppendLine("if (string.IsNullOrWhiteSpace(value))");
                else
                    sb.AppendLine("if (value == 0)");
                sb.IncreaseIndent();
                sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"EMPTY\", \"{info.TypeName} must not be empty.\");");
                sb.DecreaseIndent();
            }
            foreach (var validator in info.CustomValidators)
            {
                sb.OpenBrace();
                sb.AppendLine($"var customError = {validator}.Validate(value);");
                sb.AppendLine("if (customError.IsError)");
                sb.IncreaseIndent();
                sb.AppendLine("return customError;");
                sb.DecreaseIndent();
                sb.CloseBrace();
            }
            sb.AppendLine("return global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError.None;");
            sb.CloseBrace();
            sb.AppendLine();
        }

        var sidCreateExType = !string.IsNullOrEmpty(info.CustomExceptionType)
            ? (info.CustomExceptionType!.StartsWith("global::", StringComparison.Ordinal) ? info.CustomExceptionType : $"global::{info.CustomExceptionType}")
            : "global::EricksonLopez.DomainPrimitives.DomainPrimitiveValidationException";
        // Create()
        sb.AppendLine($"/// <summary>Creates a validated <see cref=\"{info.TypeName}\"/> from an existing <c>{backingType.Replace("global::", "")}</c> value.</summary>");
        sb.AppendLine("/// <param name=\"value\">The raw backing identifier value.</param>");
        sb.AppendLine($"/// <returns>A validated <see cref=\"{info.TypeName}\"/> wrapping <paramref name=\"value\"/>.</returns>");
        if (info.IsStringBacked)
            sb.AppendLine("/// <exception cref=\"global::System.ArgumentNullException\"><paramref name=\"value\"/> is <see langword=\"null\"/>.</exception>");
        if (hasValidation)
            sb.AppendLine($"/// <exception cref=\"{sidCreateExType}\"><paramref name=\"value\"/> fails identifier validation rules.</exception>");
        sb.AppendLine("[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]");
        sb.AppendLine($"public static {info.TypeName} Create({backingType} value)");
        sb.OpenBrace();
        if (info.IsStringBacked)
        {
            sb.AppendLine("global::System.ArgumentNullException.ThrowIfNull(value);");
            sb.AppendLine("if (value.Length <= 4096)");
            sb.OpenBrace();
            sb.AppendLine("try { value = value.Normalize(global::System.Text.NormalizationForm.FormC); }");
            if (!string.IsNullOrEmpty(info.CustomExceptionType))
                sb.AppendLine($"catch (global::System.ArgumentException) {{ throw new {info.CustomExceptionType}(\"Value contains invalid or unpaired Unicode code points.\"); }}");
            else
                sb.AppendLine("catch (global::System.ArgumentException ex) { throw new global::EricksonLopez.DomainPrimitives.DomainPrimitiveValidationException(new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"INVALID_UNICODE\", \"Value contains invalid or unpaired Unicode code points.\"), ex); }");
            sb.CloseBrace();
        }
        if (hasValidation)
        {
            sb.AppendLine("var error = TryValidate(value);");
            sb.AppendLine("if (error.IsError)");
            sb.IncreaseIndent();
            if (!string.IsNullOrEmpty(info.CustomExceptionType))
            {
                sb.AppendLine($"throw new {info.CustomExceptionType}(error.Message);");
            }
            else
            {
                sb.AppendLine("throw new global::EricksonLopez.DomainPrimitives.DomainPrimitiveValidationException(error);");
            }
            sb.DecreaseIndent();
        }
        sb.AppendLine("return new(value);");
        sb.CloseBrace();
        sb.AppendLine();



        sb.AppendLine($"/// <summary>Attempts to create a validated <see cref=\"{info.TypeName}\"/> instance without throwing on validation failure.</summary>");
        sb.AppendLine("/// <param name=\"value\">The raw backing identifier value.</param>");
        sb.AppendLine($"/// <param name=\"result\">When this method returns <see langword=\"true\"/>, contains the created <see cref=\"{info.TypeName}\"/>; otherwise, <see langword=\"default\"/>.</param>");
        sb.AppendLine("/// <param name=\"validationError\">When this method returns <see langword=\"false\"/>, contains the structured validation error; otherwise, <see cref=\"global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError.None\"/>.</param>");
        sb.AppendLine("/// <returns><see langword=\"true\"/> if <paramref name=\"value\"/> passed validation; otherwise, <see langword=\"false\"/>.</returns>");
        sb.AppendLine("[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]");
        sb.AppendLine($"public static bool TryCreate({(info.IsStringBacked ? "string?" : backingType)} value, out {info.TypeName} result, out global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError validationError)");
        sb.OpenBrace();
        if (info.IsStringBacked)
        {
            sb.AppendLine("if (value is null)");
            sb.OpenBrace();
            sb.AppendLine("result = default;");
            sb.AppendLine($"validationError = new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"NULL_INPUT\", \"Value cannot be null.\");");
            sb.AppendLine("return false;");
            sb.CloseBrace();
            sb.AppendLine("if (value.Length <= 4096)");
            sb.OpenBrace();
            sb.AppendLine("try { value = value.Normalize(global::System.Text.NormalizationForm.FormC); }");
            sb.AppendLine("catch (global::System.ArgumentException) { result = default; validationError = new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"INVALID_UNICODE\", \"Value contains invalid or unpaired Unicode code points.\"); return false; }");
            sb.CloseBrace();
        }
        if (hasValidation)
        {
            sb.AppendLine("validationError = TryValidate(value);");
            sb.AppendLine("if (validationError.IsError)");
            sb.OpenBrace();
            sb.AppendLine("result = default;");
            sb.AppendLine("return false;");
            sb.CloseBrace();
        }
        else
        {
            sb.AppendLine("validationError = global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError.None;");
        }
        sb.AppendLine($"result = new {info.TypeName}(value);");
        sb.AppendLine("return true;");
        sb.CloseBrace();
        sb.AppendLine();

        // Empty
        sb.AppendLine($"/// <summary>Gets the empty or uninitialized sentinel value for <see cref=\"{info.TypeName}\"/>.</summary>");
        if (info.IsStringBacked && !info.RejectEmpty)
            sb.AppendLine($"public static {info.TypeName} Empty {{ get => new(string.Empty); }}");
        else
            sb.AppendLine($"public static {info.TypeName} Empty {{ get => default; }}");
        sb.AppendLine();
    }

    private static void GenerateParsing(SourceBuilder sb, StrongIdTypeInfo info)
    {
        var backingType = info.IsGuidBacked ? "global::System.Guid" : info.BackingTypeName;

        sb.AppendLine("// ─── Parsing (IParsable, ISpanParsable, IUtf8SpanParsable) ───────");
        sb.AppendLine();

        // Parse(string)
        sb.AppendLine($"/// <summary>Parses a string representation into a validated <see cref=\"{info.TypeName}\"/> using default formatting rules.</summary>");
        sb.AppendLine("/// <param name=\"s\">The string representation of the identifier.</param>");
        sb.AppendLine($"/// <returns>A validated <see cref=\"{info.TypeName}\"/> parsed from <paramref name=\"s\"/>.</returns>");
        sb.AppendLine("/// <exception cref=\"global::System.FormatException\"><paramref name=\"s\"/> is not a valid representation or fails domain validation.</exception>");
        sb.AppendLine($"public static {info.TypeName} Parse(string s) => Parse(s, null);");
        sb.AppendLine($"/// <summary>Parses a string representation into a validated <see cref=\"{info.TypeName}\"/> using <paramref name=\"provider\"/>.</summary>");
        sb.AppendLine("/// <param name=\"s\">The string representation of the identifier.</param>");
        sb.AppendLine("/// <param name=\"provider\">An object that supplies culture-specific formatting information, or <see langword=\"null\"/>.</param>");
        sb.AppendLine($"/// <returns>A validated <see cref=\"{info.TypeName}\"/> parsed from <paramref name=\"s\"/>.</returns>");
        sb.AppendLine("/// <exception cref=\"global::System.FormatException\"><paramref name=\"s\"/> is not a valid representation or fails domain validation.</exception>");
        sb.AppendLine($"public static {info.TypeName} Parse(string s, global::System.IFormatProvider? provider)");
        sb.OpenBrace();
        sb.AppendLine("if (TryParse(s, provider, out var result)) return result;");
        sb.AppendLine($"throw new global::System.FormatException(\"The input value is not valid for {info.TypeName}.\");");
        sb.CloseBrace();
        sb.AppendLine();

        // TryParse(string)
        sb.AppendLine($"/// <summary>Attempts to parse a string representation into a validated <see cref=\"{info.TypeName}\"/>.</summary>");
        sb.AppendLine("/// <param name=\"s\">The string representation to parse, or <see langword=\"null\"/>.</param>");
        sb.AppendLine("/// <param name=\"provider\">An object that supplies culture-specific formatting information, or <see langword=\"null\"/>.</param>");
        sb.AppendLine($"/// <param name=\"result\">When this method returns <see langword=\"true\"/>, contains the parsed <see cref=\"{info.TypeName}\"/>; otherwise, <see langword=\"default\"/>.</param>");
        sb.AppendLine("/// <returns><see langword=\"true\"/> if <paramref name=\"s\"/> was parsed and validated successfully; otherwise, <see langword=\"false\"/>.</returns>");
        sb.AppendLine($"public static bool TryParse([global::System.Diagnostics.CodeAnalysis.NotNullWhen(true)] string? s, global::System.IFormatProvider? provider, out {info.TypeName} result)");
        sb.OpenBrace();
        if (info.IsGuidBacked)
        {
            sb.AppendLine("if (global::System.Guid.TryParse(s, out var parsed))");
            sb.OpenBrace();
            sb.AppendLine($"return TryCreate(parsed, out result, out _);");
            sb.CloseBrace();
        }
        else if (info.IsIntegerBacked)
        {
            sb.AppendLine($"if ({backingType}.TryParse(s, provider, out var parsed))");
            sb.OpenBrace();
            sb.AppendLine($"return TryCreate(parsed, out result, out _);");
            sb.CloseBrace();
        }
        else // string-backed
        {
            sb.AppendLine("if (s is not null)");
            sb.OpenBrace();
            sb.AppendLine($"return TryCreate(s, out result, out _);");
            sb.CloseBrace();
        }
        sb.AppendLine($"result = default;");
        sb.AppendLine("return false;");
        sb.CloseBrace();
        sb.AppendLine();

        // Parse(ReadOnlySpan<char>)
        sb.AppendLine($"/// <summary>Parses a character span into a validated <see cref=\"{info.TypeName}\"/>.</summary>");
        sb.AppendLine("/// <param name=\"s\">The character span containing the identifier.</param>");
        sb.AppendLine("/// <param name=\"provider\">An object that supplies culture-specific formatting information, or <see langword=\"null\"/>.</param>");
        sb.AppendLine($"/// <returns>A validated <see cref=\"{info.TypeName}\"/> parsed from <paramref name=\"s\"/>.</returns>");
        sb.AppendLine("/// <exception cref=\"global::System.FormatException\"><paramref name=\"s\"/> is not a valid representation or fails domain validation.</exception>");
        sb.AppendLine($"public static {info.TypeName} Parse(global::System.ReadOnlySpan<char> s, global::System.IFormatProvider? provider = null)");
        sb.OpenBrace();
        sb.AppendLine($"if (TryParse(s, provider, out var result)) return result;");
        sb.AppendLine("throw new global::System.FormatException(\"The span value is not valid.\");");
        sb.CloseBrace();
        sb.AppendLine();

        // TryParse(ReadOnlySpan<char>)
        sb.AppendLine($"/// <summary>Attempts to parse a character span into a validated <see cref=\"{info.TypeName}\"/>.</summary>");
        sb.AppendLine("/// <param name=\"s\">The character span containing the identifier.</param>");
        sb.AppendLine("/// <param name=\"provider\">An object that supplies culture-specific formatting information, or <see langword=\"null\"/>.</param>");
        sb.AppendLine($"/// <param name=\"result\">When this method returns <see langword=\"true\"/>, contains the parsed <see cref=\"{info.TypeName}\"/>; otherwise, <see langword=\"default\"/>.</param>");
        sb.AppendLine("/// <returns><see langword=\"true\"/> if <paramref name=\"s\"/> was parsed and validated successfully; otherwise, <see langword=\"false\"/>.</returns>");
        sb.AppendLine($"public static bool TryParse(global::System.ReadOnlySpan<char> s, global::System.IFormatProvider? provider, out {info.TypeName} result)");
        sb.OpenBrace();
        if (info.IsGuidBacked)
        {
            sb.AppendLine("if (global::System.Guid.TryParse(s, out var parsed))");
        }
        else if (info.IsIntegerBacked)
        {
            sb.AppendLine($"if ({backingType}.TryParse(s, provider, out var parsed))");
        }
        else
        {
            sb.AppendLine("if (s.Length <= 4096)");
        }
        sb.OpenBrace();
        if (info.IsStringBacked)
            sb.AppendLine($"return TryCreate(s.ToString(), out result, out _);");
        else
            sb.AppendLine($"return TryCreate(parsed, out result, out _);");
        sb.CloseBrace();
        sb.AppendLine("result = default;");
        sb.AppendLine("return false;");
        sb.CloseBrace();
        sb.AppendLine();

        // Parse(ReadOnlySpan<byte>) — UTF-8
        sb.AppendLine("#if NET8_0_OR_GREATER");
        sb.AppendLine($"/// <summary>Parses a UTF-8 byte span into a validated <see cref=\"{info.TypeName}\"/>.</summary>");
        sb.AppendLine("/// <param name=\"utf8\">The UTF-8 encoded byte span containing the identifier.</param>");
        sb.AppendLine("/// <param name=\"provider\">An object that supplies culture-specific formatting information, or <see langword=\"null\"/>.</param>");
        sb.AppendLine($"/// <returns>A validated <see cref=\"{info.TypeName}\"/> parsed from <paramref name=\"utf8\"/>.</returns>");
        sb.AppendLine("/// <exception cref=\"global::System.FormatException\"><paramref name=\"utf8\"/> is not valid UTF-8 or fails domain validation.</exception>");
        sb.AppendLine($"public static {info.TypeName} Parse(global::System.ReadOnlySpan<byte> utf8, global::System.IFormatProvider? provider = null)");
        sb.OpenBrace();
        sb.AppendLine($"if (TryParse(utf8, provider, out var result)) return result;");
        sb.AppendLine("throw new global::System.FormatException(\"The UTF-8 span value is not valid.\");");
        sb.CloseBrace();
        sb.AppendLine();

        // TryParse(ReadOnlySpan<byte>)
        sb.AppendLine($"/// <summary>Attempts to parse a UTF-8 byte span into a validated <see cref=\"{info.TypeName}\"/>.</summary>");
        sb.AppendLine("/// <param name=\"utf8\">The UTF-8 encoded byte span containing the identifier.</param>");
        sb.AppendLine("/// <param name=\"provider\">An object that supplies culture-specific formatting information, or <see langword=\"null\"/>.</param>");
        sb.AppendLine($"/// <param name=\"result\">When this method returns <see langword=\"true\"/>, contains the parsed <see cref=\"{info.TypeName}\"/>; otherwise, <see langword=\"default\"/>.</param>");
        sb.AppendLine("/// <returns><see langword=\"true\"/> if <paramref name=\"utf8\"/> was parsed and validated successfully; otherwise, <see langword=\"false\"/>.</returns>");
        sb.AppendLine($"public static bool TryParse(global::System.ReadOnlySpan<byte> utf8, global::System.IFormatProvider? provider, out {info.TypeName} result)");
        sb.OpenBrace();
        if (info.IsGuidBacked)
        {
            sb.AppendLine("if (global::System.Buffers.Text.Utf8Parser.TryParse(utf8, out global::System.Guid parsed, out int bytesConsumed) && bytesConsumed == utf8.Length)");
            sb.OpenBrace();
            sb.AppendLine($"return TryCreate(parsed, out result, out _);");
            sb.CloseBrace();
            sb.AppendLine("if (utf8.Length >= 32 && utf8.Length <= 68)");
            sb.OpenBrace();
            sb.AppendLine("global::System.Span<char> guidChars = stackalloc char[68];");
            sb.AppendLine("if (global::System.Text.Unicode.Utf8.ToUtf16(utf8, guidChars, out _, out int gw, replaceInvalidSequences: false) == global::System.Buffers.OperationStatus.Done && global::System.Guid.TryParse(guidChars.Slice(0, gw), out var fallbackGuid))");
            sb.OpenBrace();
            sb.AppendLine($"return TryCreate(fallbackGuid, out result, out _);");
            sb.CloseBrace();
            sb.CloseBrace();
            sb.AppendLine("result = default;");
            sb.AppendLine("return false;");
        }
        else if (info.IsIntegerBacked)
        {
            sb.AppendLine($"if ({backingType}.TryParse(utf8, provider, out var parsed))");
            sb.OpenBrace();
            sb.AppendLine($"return TryCreate(parsed, out result, out _);");
            sb.CloseBrace();
            sb.AppendLine("result = default;");
            sb.AppendLine("return false;");
        }
        else
        {
            sb.AppendLine("if (utf8.Length > 16384) { result = default; return false; }");
            sb.AppendLine("int maxChars = global::System.Text.Encoding.UTF8.GetMaxCharCount(utf8.Length);");
            sb.AppendLine("if (maxChars <= 256)");
            sb.OpenBrace();
            sb.AppendLine("global::System.Span<char> chars = stackalloc char[maxChars];");
            sb.AppendLine("if (global::System.Text.Unicode.Utf8.ToUtf16(utf8, chars, out _, out int written, replaceInvalidSequences: false) != global::System.Buffers.OperationStatus.Done) { result = default; return false; }");
            sb.AppendLine("return TryParse((global::System.ReadOnlySpan<char>)chars.Slice(0, written), provider, out result);");
            sb.CloseBrace();
            sb.AppendLine("else");
            sb.OpenBrace();
            sb.AppendLine("var rented = global::System.Buffers.ArrayPool<char>.Shared.Rent(maxChars);");
            sb.AppendLine("try");
            sb.OpenBrace();
            sb.AppendLine("if (global::System.Text.Unicode.Utf8.ToUtf16(utf8, rented, out _, out int written, replaceInvalidSequences: false) != global::System.Buffers.OperationStatus.Done) { result = default; return false; }");
            sb.AppendLine("return TryParse((global::System.ReadOnlySpan<char>)global::System.MemoryExtensions.AsSpan(rented, 0, written), provider, out result);");
            sb.CloseBrace();
            sb.AppendLine("finally");
            sb.OpenBrace();
            sb.AppendLine("global::System.Buffers.ArrayPool<char>.Shared.Return(rented, clearArray: true);");
            sb.CloseBrace();
            sb.CloseBrace();
        }
        sb.CloseBrace();
        sb.AppendLine("#endif");
        sb.AppendLine();
    }

    private static void GenerateFormatting(SourceBuilder sb, StrongIdTypeInfo info)
    {
        var backingType = info.IsGuidBacked ? "global::System.Guid" : info.BackingTypeName;

        sb.AppendLine("// ─── Formatting (IFormattable, ISpanFormattable, IUtf8SpanFormattable) ───");
        sb.AppendLine();

        sb.AppendLine("/// <summary>Deconstructs this identifier into its underlying value.</summary>");
        sb.AppendLine("/// <param name=\"value\">When this method returns, receives the underlying identifier value.</param>");
        if (info.RejectEmpty)
            sb.AppendLine("/// <exception cref=\"global::System.InvalidOperationException\">The instance is the uninitialized <see langword=\"default\"/> value.</exception>");
        sb.AppendLine("public void Deconstruct(out " + backingType + " value) => value = Value;");
        sb.AppendLine();
        sb.AppendLine("/// <summary>Returns the string representation of the underlying identifier value, or an empty string when <see cref=\"IsDefault\"/> is <see langword=\"true\"/>.</summary>");
        sb.AppendLine("/// <returns>The formatted identifier value, or <see cref=\"string.Empty\"/> for uninitialized instances.</returns>");
        if (info.IsGuidBacked || info.IsIntegerBacked)
            sb.AppendLine("public override string ToString() => IsDefault ? string.Empty : _value.ToString()!;");
        else
            sb.AppendLine("public override string ToString() => _value ?? string.Empty;");
        sb.AppendLine();

        sb.AppendLine("/// <summary>Formats the underlying identifier value using the specified format string and format provider.</summary>");
        sb.AppendLine("/// <param name=\"format\">A standard or custom format string, or <see langword=\"null\"/>.</param>");
        sb.AppendLine("/// <param name=\"formatProvider\">An object that supplies culture-specific formatting information, or <see langword=\"null\"/>.</param>");
        sb.AppendLine("/// <returns>The formatted identifier value, or <see cref=\"string.Empty\"/> for uninitialized instances.</returns>");
        sb.AppendLine("public string ToString(string? format, global::System.IFormatProvider? formatProvider = null)");
        if (info.IsGuidBacked || info.IsIntegerBacked)
            sb.AppendLine("    => IsDefault ? string.Empty : _value.ToString(format, formatProvider);");
        else
            sb.AppendLine("    => _value ?? string.Empty;");
        sb.AppendLine();

        // ISpanFormattable
        sb.AppendLine("/// <summary>Attempts to format the underlying identifier value into <paramref name=\"destination\"/>.</summary>");
        sb.AppendLine("/// <param name=\"destination\">The span in which to write the formatted characters.</param>");
        sb.AppendLine("/// <param name=\"charsWritten\">When this method returns, contains the number of characters written to <paramref name=\"destination\"/>.</param>");
        sb.AppendLine("/// <param name=\"format\">A span containing the characters that represent a standard or custom format string.</param>");
        sb.AppendLine("/// <param name=\"provider\">An optional object that supplies culture-specific formatting information.</param>");
        sb.AppendLine("/// <returns><see langword=\"true\"/> if formatting succeeded (or the instance is uninitialized); otherwise, <see langword=\"false\"/>.</returns>");
        sb.AppendLine("public bool TryFormat(global::System.Span<char> destination, out int charsWritten, global::System.ReadOnlySpan<char> format = default, global::System.IFormatProvider? provider = null)");
        if (info.IsGuidBacked)
        {
            sb.OpenBrace();
            sb.AppendLine("if (IsDefault) { charsWritten = 0; return true; }");
            sb.AppendLine("#if NET5_0_OR_GREATER");
            sb.AppendLine("return _value.TryFormat(destination, out charsWritten, format);");
            sb.AppendLine("#else");
            sb.AppendLine("var str = _value.ToString(format.Length == 0 ? \"D\" : format.ToString());");
            sb.AppendLine("if (global::System.MemoryExtensions.AsSpan(str).TryCopyTo(destination)) { charsWritten = str.Length; return true; }");
            sb.AppendLine("charsWritten = 0; return false;");
            sb.AppendLine("#endif");
            sb.CloseBrace();
        }
        else if (info.IsIntegerBacked)
        {
            sb.OpenBrace();
            sb.AppendLine("if (IsDefault) { charsWritten = 0; return true; }");
            sb.AppendLine("return _value.TryFormat(destination, out charsWritten, format, provider);");
            sb.CloseBrace();
        }
        else
        {
            sb.OpenBrace();
            sb.AppendLine("if (_value is null) { charsWritten = 0; return true; }");
            sb.AppendLine("if (global::System.MemoryExtensions.AsSpan(_value).TryCopyTo(destination))");
            sb.OpenBrace();
            sb.AppendLine("charsWritten = _value.Length;");
            sb.AppendLine("return true;");
            sb.CloseBrace();
            sb.AppendLine("charsWritten = 0;");
            sb.AppendLine("return false;");
            sb.CloseBrace();
        }
        sb.AppendLine();

        // IUtf8SpanFormattable
        sb.AppendLine("#if NET8_0_OR_GREATER");
        sb.AppendLine("/// <summary>Attempts to format the underlying identifier value as UTF-8 bytes into <paramref name=\"utf8Destination\"/>.</summary>");
        sb.AppendLine("/// <param name=\"utf8Destination\">The span in which to write the UTF-8 encoded bytes.</param>");
        sb.AppendLine("/// <param name=\"bytesWritten\">When this method returns, contains the number of bytes written to <paramref name=\"utf8Destination\"/>.</param>");
        sb.AppendLine("/// <param name=\"format\">A span containing the characters that represent a standard or custom format string.</param>");
        sb.AppendLine("/// <param name=\"provider\">An optional object that supplies culture-specific formatting information.</param>");
        sb.AppendLine("/// <returns><see langword=\"true\"/> if formatting succeeded (or the instance is uninitialized); otherwise, <see langword=\"false\"/>.</returns>");
        sb.AppendLine("public bool TryFormat(global::System.Span<byte> utf8Destination, out int bytesWritten, global::System.ReadOnlySpan<char> format = default, global::System.IFormatProvider? provider = null)");
        if (info.IsGuidBacked)
        {
            sb.OpenBrace();
            sb.AppendLine("if (IsDefault) { bytesWritten = 0; return true; }");
            sb.AppendLine("return _value.TryFormat(utf8Destination, out bytesWritten, format);");
            sb.CloseBrace();
        }
        else if (info.IsIntegerBacked)
        {
            sb.OpenBrace();
            sb.AppendLine("if (IsDefault) { bytesWritten = 0; return true; }");
            sb.AppendLine("return _value.TryFormat(utf8Destination, out bytesWritten, format, provider);");
            sb.CloseBrace();
        }
        else
        {
            sb.OpenBrace();
            sb.AppendLine("if (_value is null) { bytesWritten = 0; return true; }");
            sb.AppendLine("return global::System.Text.Encoding.UTF8.TryGetBytes(global::System.MemoryExtensions.AsSpan(_value), utf8Destination, out bytesWritten);");
            sb.CloseBrace();
        }
        sb.AppendLine("#endif");
        sb.AppendLine();
    }

    private static void GenerateOperators(SourceBuilder sb, StrongIdTypeInfo info)
    {
        var backingType = info.IsGuidBacked ? "global::System.Guid" : info.BackingTypeName;

        sb.AppendLine("// ─── Operators ────────────────────────────────────────────────────");
        sb.AppendLine();

        var cleanBacking = backingType.Replace("global::", "");
        var opSidExType = !string.IsNullOrEmpty(info.CustomExceptionType)
            ? (info.CustomExceptionType!.StartsWith("global::", StringComparison.Ordinal) ? info.CustomExceptionType : $"global::{info.CustomExceptionType}")
            : "global::EricksonLopez.DomainPrimitives.DomainPrimitiveValidationException";
        // Explicit operator TO backing type (ADR-019)
        sb.AppendLine($"/// <summary>Explicitly converts a <see cref=\"{info.TypeName}\"/> to its underlying <c>{cleanBacking}</c> value.</summary>");
        sb.AppendLine($"/// <param name=\"id\">The <see cref=\"{info.TypeName}\"/> identifier to convert.</param>");
        sb.AppendLine($"/// <returns>The underlying <c>{cleanBacking}</c> identifier value.</returns>");
        if (info.RejectEmpty)
            sb.AppendLine("/// <exception cref=\"global::System.InvalidOperationException\"><paramref name=\"id\"/> is the uninitialized <see langword=\"default\"/> value.</exception>");
        sb.AppendLine("[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]");
        sb.AppendLine($"public static explicit operator {backingType}({info.TypeName} id) => id.Value;");
        sb.AppendLine();

        // Explicit operator FROM backing type (ADR-019)
        sb.AppendLine($"/// <summary>Explicitly converts a raw <c>{cleanBacking}</c> value to a <see cref=\"{info.TypeName}\"/>, enforcing identifier validation.</summary>");
        sb.AppendLine($"/// <param name=\"value\">The raw <c>{cleanBacking}</c> value to convert.</param>");
        sb.AppendLine($"/// <returns>A validated <see cref=\"{info.TypeName}\"/> wrapping <paramref name=\"value\"/>.</returns>");
        if (info.IsStringBacked)
            sb.AppendLine("/// <exception cref=\"global::System.ArgumentNullException\"><paramref name=\"value\"/> is <see langword=\"null\"/>.</exception>");
        if (info.RejectEmpty || info.CustomValidators.Length > 0 || info.IsStringBacked)
            sb.AppendLine($"/// <exception cref=\"{opSidExType}\"><paramref name=\"value\"/> fails identifier validation rules.</exception>");
        sb.AppendLine("[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]");
        sb.AppendLine($"public static explicit operator {info.TypeName}({backingType} value) => Create(value);");
        sb.AppendLine();

        // Backing type equality operators
        sb.AppendLine($"/// <summary>Determines whether an initialized <see cref=\"{info.TypeName}\"/> equals a raw <c>{cleanBacking}</c> value.</summary>");
        sb.AppendLine($"/// <param name=\"left\">The <see cref=\"{info.TypeName}\"/> identifier to compare.</param>");
        sb.AppendLine($"/// <param name=\"right\">The raw <c>{cleanBacking}</c> value to compare.</param>");
        sb.AppendLine("/// <returns><see langword=\"true\"/> if <paramref name=\"left\"/> is not <see langword=\"default\"/> and its underlying value equals <paramref name=\"right\"/>; otherwise, <see langword=\"false\"/>.</returns>");
        sb.AppendLine($"public static bool operator ==({info.TypeName} left, {backingType} right) => !left.IsDefault && left._value == right;");
        sb.AppendLine($"/// <summary>Determines whether a <see cref=\"{info.TypeName}\"/> does not equal a raw <c>{cleanBacking}</c> value.</summary>");
        sb.AppendLine($"/// <param name=\"left\">The <see cref=\"{info.TypeName}\"/> identifier to compare.</param>");
        sb.AppendLine($"/// <param name=\"right\">The raw <c>{cleanBacking}</c> value to compare.</param>");
        sb.AppendLine("/// <returns><see langword=\"true\"/> if <paramref name=\"left\"/> is <see langword=\"default\"/> or its underlying value does not equal <paramref name=\"right\"/>; otherwise, <see langword=\"false\"/>.</returns>");
        sb.AppendLine($"public static bool operator !=({info.TypeName} left, {backingType} right) => left.IsDefault || left._value != right;");
        sb.AppendLine($"/// <summary>Determines whether a raw <c>{cleanBacking}</c> value equals an initialized <see cref=\"{info.TypeName}\"/>.</summary>");
        sb.AppendLine($"/// <param name=\"left\">The raw <c>{cleanBacking}</c> value to compare.</param>");
        sb.AppendLine($"/// <param name=\"right\">The <see cref=\"{info.TypeName}\"/> identifier to compare.</param>");
        sb.AppendLine("/// <returns><see langword=\"true\"/> if <paramref name=\"right\"/> is not <see langword=\"default\"/> and its underlying value equals <paramref name=\"left\"/>; otherwise, <see langword=\"false\"/>.</returns>");
        sb.AppendLine($"public static bool operator ==({backingType} left, {info.TypeName} right) => !right.IsDefault && left == right._value;");
        sb.AppendLine($"/// <summary>Determines whether a raw <c>{cleanBacking}</c> value does not equal a <see cref=\"{info.TypeName}\"/>.</summary>");
        sb.AppendLine($"/// <param name=\"left\">The raw <c>{cleanBacking}</c> value to compare.</param>");
        sb.AppendLine($"/// <param name=\"right\">The <see cref=\"{info.TypeName}\"/> identifier to compare.</param>");
        sb.AppendLine("/// <returns><see langword=\"true\"/> if <paramref name=\"right\"/> is <see langword=\"default\"/> or its underlying value does not equal <paramref name=\"left\"/>; otherwise, <see langword=\"false\"/>.</returns>");
        sb.AppendLine($"public static bool operator !=({backingType} left, {info.TypeName} right) => right.IsDefault || left != right._value;");
        sb.AppendLine();
    }
}







