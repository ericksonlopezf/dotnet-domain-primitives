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
/// Source generator that augments partial record structs decorated with <c>[ValueObject]</c>.
/// Generates validation factory methods (<c>Create</c>, <c>TryCreate</c>), BCL interface
/// implementations (<c>IParsable</c>, <c>ISpanParsable</c>, <c>IUtf8SpanParsable</c>, <c>IFormattable</c>, <c>ISpanFormattable</c>, <c>IUtf8SpanFormattable</c>), and
/// infrastructure (<c>JsonConverter</c>, <c>TypeConverter</c>).
/// </summary>
[Generator(LanguageNames.CSharp)]
internal sealed class ValueObjectGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var valueObjects = context.SyntaxProvider
            .ForAttributeWithMetadataName(
                EricksonLopez.DomainPrimitives.Generators.Shared.GeneratorShared.ValueObjectFqn,
                predicate: static (node, ct) => EricksonLopez.DomainPrimitives.Generators.Shared.GeneratorShared.IsReadonlyRecordStruct(node, ct),
                transform: static (ctx, ct) => ExtractTypeInfo(ctx.SemanticModel, (RecordDeclarationSyntax)ctx.TargetNode, ct))
            .Where(static info => info is not null)
            .Select(static (info, _) => info!);

        context.RegisterSourceOutput(valueObjects, static (spc, info) =>
        {
            var source = GenerateValueObject(info);
            var hintName = EricksonLopez.DomainPrimitives.Internal.GeneratorSharedCatalog.BuildHintName(info.Namespace, info.ContainingTypes.Values, info.TypeName);
            spc.AddSource(hintName, source);
        });
    }

    internal static ValueObjectTypeInfo? ExtractTypeInfo(
        SemanticModel semanticModel,
        RecordDeclarationSyntax recordSyntax,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var typeSymbol = (INamedTypeSymbol)semanticModel.GetDeclaredSymbol(recordSyntax, ct)!;

        if (!typeSymbol.GetAttributes().Any(static attr => attr.AttributeClass?.Name == "ValueObjectAttribute"))
            return null;

        var properties = ImmutableArray.CreateBuilder<ValueObjectPropertyInfo>();

        foreach (var member in typeSymbol.GetMembers())
        {
            if (member is IPropertySymbol propSymbol &&
                !propSymbol.IsStatic &&
                propSymbol.DeclaredAccessibility == Accessibility.Public)
            {
                var name = propSymbol.Name;
                var camelCase = char.ToLowerInvariant(name[0]) + name.Substring(1);
                var isValueType = propSymbol.Type.IsValueType;
                var isNullable = propSymbol.NullableAnnotation == NullableAnnotation.Annotated ||
                                 (propSymbol.Type is INamedTypeSymbol nts && nts.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T);
                var unwrapped = (propSymbol.Type is INamedTypeSymbol nullableNamed && nullableNamed.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)
                    ? nullableNamed.TypeArguments[0]
                    : propSymbol.Type;
                var isParsable = unwrapped.AllInterfaces.Any(static i => i.Name == "IParsable" || i.Name == "IDomainPrimitive")
                    || unwrapped.GetAttributes().Any(static a => a.AttributeClass?.ContainingNamespace?.ToDisplayString() == "EricksonLopez.DomainPrimitives");
                var isImmArray = unwrapped is INamedTypeSymbol immSym && immSym.Name == "ImmutableArray"
                    && immSym.ContainingNamespace?.ToDisplayString() == "System.Collections.Immutable";
                string? elemType = null;
                bool isSeq = false;
                if (isImmArray && unwrapped is INamedTypeSymbol immGeneric && immGeneric.TypeArguments.Length == 1)
                {
                    elemType = immGeneric.TypeArguments[0].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
                    isSeq = true;
                }
                else if (unwrapped.SpecialType != SpecialType.System_String)
                {
                    var ienum = (unwrapped as INamedTypeSymbol)?.IsGenericType == true && unwrapped.Name.StartsWith("IEnumerable", StringComparison.Ordinal)
                        ? (INamedTypeSymbol)unwrapped
                        : unwrapped.AllInterfaces.FirstOrDefault(static i => i.IsGenericType && i.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T);
                    if (ienum is not null && ienum.TypeArguments.Length == 1)
                    {
                        elemType = ienum.TypeArguments[0].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
                        isSeq = true;
                    }
                }
                properties.Add(new ValueObjectPropertyInfo(
                    Name: name,
                    TypeName: propSymbol.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                    CamelCaseName: camelCase,
                    IsValueType: isValueType,
                    IsNullable: isNullable,
                    IsParsable: isParsable,
                    IsImmutableArray: isImmArray,
                    IsEnumerableSequence: isSeq,
                    ElementTypeName: elemType));
            }
        }

        // Extract containing types for nested type support
        var containingList = EricksonLopez.DomainPrimitives.Internal.GeneratorSharedCatalog.ExtractContainingTypeDeclarations(typeSymbol);

        var defaults = GeneratorHelpers.ExtractAssemblyDefaults(semanticModel.Compilation);

        return new ValueObjectTypeInfo(
            Namespace: typeSymbol.ContainingNamespace.IsGlobalNamespace ? string.Empty : typeSymbol.ContainingNamespace.ToDisplayString(),
            TypeName: typeSymbol.Name,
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
            Properties: new EquatableArray<ValueObjectPropertyInfo>(properties.ToImmutable()),
            CustomExceptionType: defaults.ExceptionTypeFullName);
    }

    internal static string GenerateValueObject(ValueObjectTypeInfo info)
    {
        var sb = new SourceBuilder();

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

        // Type declaration with attributes
        sb.AppendLine("[global::System.CodeDom.Compiler.GeneratedCode(\"EricksonLopez.DomainPrimitives.Generators\", \"4.0.0\")]");
        sb.AppendLine("[global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]");
        sb.AppendLine($"[global::System.Text.Json.Serialization.JsonConverter(typeof({info.TypeName}JsonConverter))]");
        sb.AppendLine($"[global::System.ComponentModel.TypeConverter(typeof({info.TypeName}TypeConverter))]");
        sb.AppendLine($"[global::System.Diagnostics.DebuggerDisplay(\"{{{info.TypeName}}}({{IsDefault ? \\\"<default>\\\" : ToString()}})\")]");
        sb.AppendLine("[global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Auto)]");
        sb.AppendLine($"{info.Accessibility} readonly partial record struct {info.TypeName} :");
        sb.IncreaseIndent();
        sb.AppendLine($"global::EricksonLopez.DomainPrimitives.IDomainPrimitive<{info.TypeName}>,");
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
        sb.AppendLine($"global::System.Numerics.IEqualityOperators<{info.TypeName}, {info.TypeName}, bool>");
        sb.DecreaseIndent();
        sb.OpenBrace();

        if (info.Properties.Length == 0)
        {
            sb.AppendLine("/// <summary>Gets a value indicating whether this instance represents the uninitialized <see langword=\"default\"/> value.</summary>");
            sb.AppendLine("public bool IsDefault => true;");
            sb.AppendLine();
        }
        else
        {
            sb.AppendLine("private bool _isInitialized { get; init; }");
            sb.AppendLine();
            sb.AppendLine("private bool HasNullRequiredComponent()");
            sb.OpenBrace();
            foreach (var p in info.Properties.Values)
            {
                if (!p.IsNullable)
                {
                    if (!p.IsValueType)
                    {
                        sb.AppendLine($"if ({p.Name} is null) return true;");
                    }
                    else if (p.IsImmutableArray)
                    {
                        sb.AppendLine($"if ({p.Name}.IsDefault) return true;");
                    }
                }
            }
            sb.AppendLine("return false;");
            sb.CloseBrace();
            sb.AppendLine();
            sb.AppendLine("/// <summary>Gets a value indicating whether this instance was created via <see langword=\"default\"/> rather than a factory method, or has invalidated invariants.</summary>");
            sb.AppendLine("public bool IsDefault");
            sb.OpenBrace();
            sb.AppendLine("get");
            sb.OpenBrace();
            sb.AppendLine("if (!_isInitialized || HasNullRequiredComponent()) return true;");
            sb.AppendLine("var err = global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError.None;");
            sb.AppendLine("var copy = this;");
            sb.AppendLine("Validate(ref copy, ref err);");
            sb.AppendLine("return err.IsError;");
            sb.CloseBrace();
            sb.CloseBrace();
            sb.AppendLine();
        }

        sb.AppendLine("#if NET7_0_OR_GREATER");
        sb.AppendLine("/// <inheritdoc/>");
        sb.AppendLine($"public static string PrimitiveName => \"{info.TypeName}\";");
        sb.AppendLine("#endif");
        sb.AppendLine();

        sb.AppendLine($"/// <summary>Defines canonical validation error codes for <see cref=\"{info.TypeName}\"/>.</summary>");
        sb.AppendLine("public static class Errors");
        sb.OpenBrace();
        sb.AppendLine("/// <summary>Error code emitted when a required component is <see langword=\"null\"/> or uninitialized.</summary>");
        sb.AppendLine("public const string NullInput = \"NULL_INPUT\";");
        sb.AppendLine("/// <summary>Error code emitted when cross-property validation fails.</summary>");
        sb.AppendLine("public const string Invariant = \"INVARIANT\";");
        sb.CloseBrace();
        sb.AppendLine();

        GenerateValidationHook(sb, info);

        GenerateCopyConstructor(sb, info);

        GenerateFactoryMethods(sb, info);

        GenerateSequenceEquality(sb, info);

        GenerateParsing(sb, info);

        GenerateFormatting(sb, info);

        GenerateTypeConverter(sb, info);

        GenerateJsonConverter(sb, info);

        sb.CloseBrace(); // close type

        foreach (var _ in info.ContainingTypes.Values)
        {
            sb.CloseBrace();
        }

        return sb.ToString();
    }

    private static void GenerateValidationHook(SourceBuilder sb, ValueObjectTypeInfo info)
    {
        sb.AppendLine("// ─── Validation Hook ─────────────────────────────────────────────────");
        sb.AppendLine("/// <summary>");
        sb.AppendLine("/// Implement this partial method to add cross-property validation logic.");
        sb.AppendLine("/// Set <paramref name=\"error\"/> to a non-default <see cref=\"global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError\"/> to indicate failure.");
        sb.AppendLine("/// </summary>");
        sb.AppendLine("/// <param name=\"value\">The candidate value object instance being validated or normalized.</param>");
        sb.AppendLine("/// <param name=\"error\">The validation error reference to populate on failure.</param>");
        sb.AppendLine($"static partial void Validate(ref {info.TypeName} value, ref global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError error);");
        sb.AppendLine();
    }

    private static void GenerateCopyConstructor(SourceBuilder sb, ValueObjectTypeInfo info)
    {
        var voExType = !string.IsNullOrEmpty(info.CustomExceptionType)
            ? (info.CustomExceptionType!.StartsWith("global::", StringComparison.Ordinal) ? info.CustomExceptionType : $"global::{info.CustomExceptionType}")
            : "global::EricksonLopez.DomainPrimitives.DomainPrimitiveValidationException";
        sb.AppendLine("// ─── Copy Constructor ('with' expression invariant re-validation) ──");
        sb.AppendLine($"/// <summary>Initializes a new instance of the <see cref=\"{info.TypeName}\"/> struct by copying <paramref name=\"original\"/> and re-validating domain invariants.</summary>");
        sb.AppendLine($"/// <param name=\"original\">The source <see cref=\"{info.TypeName}\"/> instance to copy.</param>");
        sb.AppendLine($"/// <exception cref=\"{voExType}\">The copied state violates cross-property domain invariants.</exception>");
        sb.AppendLine($"public {info.TypeName}({info.TypeName} original)");
        sb.OpenBrace();
        sb.AppendLine("this = original;");
        sb.AppendLine("var err = global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError.None;");
        sb.AppendLine("var copy = this;");
        sb.AppendLine("Validate(ref copy, ref err);");
        sb.AppendLine("this = copy;");
        sb.AppendLine("if (err.IsError)");
        sb.OpenBrace();
        if (!string.IsNullOrEmpty(info.CustomExceptionType))
        {
            sb.AppendLine($"throw new {info.CustomExceptionType}(err.Message);");
        }
        else
        {
            sb.AppendLine("throw new global::EricksonLopez.DomainPrimitives.DomainPrimitiveValidationException(err);");
        }
        sb.CloseBrace();
        sb.CloseBrace();
        sb.AppendLine();
    }

    private static void GenerateFactoryMethods(SourceBuilder sb, ValueObjectTypeInfo info)
    {
        sb.AppendLine("// ─── Factory Methods ──────────────────────────────────────────────────");
        sb.AppendLine();

        if (info.Properties.Length == 0) return;

        var parameters = string.Join(", ", info.Properties.Values.Select(p => $"{p.TypeName} {p.CamelCaseName}"));
        var assignments = string.Join(", ", info.Properties.Values.Select(p => $"{p.Name} = {p.CamelCaseName}"));

        var voCreateExType = !string.IsNullOrEmpty(info.CustomExceptionType)
            ? (info.CustomExceptionType!.StartsWith("global::", StringComparison.Ordinal) ? info.CustomExceptionType : $"global::{info.CustomExceptionType}")
            : "global::EricksonLopez.DomainPrimitives.DomainPrimitiveValidationException";

        // Create(...)
        sb.AppendLine($"/// <summary>Creates a validated <see cref=\"{info.TypeName}\"/> instance from its component values.</summary>");
        foreach (var p in info.Properties.Values)
        {
            sb.AppendLine($"/// <param name=\"{p.CamelCaseName}\">The value for the <see cref=\"{p.Name}\"/> component.</param>");
        }
        sb.AppendLine($"/// <returns>A validated <see cref=\"{info.TypeName}\"/> instance.</returns>");
        sb.AppendLine($"/// <exception cref=\"{voCreateExType}\">A required component is <see langword=\"null\"/> or cross-property validation fails.</exception>");
        sb.AppendLine("[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]");
        sb.AppendLine($"public static {info.TypeName} Create({parameters})");
        sb.OpenBrace();
        foreach (var p in info.Properties.Values)
        {
            if (!p.IsNullable && !p.IsValueType)
            {
                sb.AppendLine($"if ({p.CamelCaseName} is null)");
                sb.OpenBrace();
                sb.AppendLine($"var nullErr = new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(Errors.NullInput, \"Property '{p.Name}' of {info.TypeName} cannot be null.\");");
                if (!string.IsNullOrEmpty(info.CustomExceptionType))
                    sb.AppendLine($"throw new {info.CustomExceptionType}(nullErr.Message);");
                else
                    sb.AppendLine("throw new global::EricksonLopez.DomainPrimitives.DomainPrimitiveValidationException(nullErr);");
                sb.CloseBrace();
            }
            else if (!p.IsNullable && p.IsImmutableArray)
            {
                sb.AppendLine($"if ({p.CamelCaseName}.IsDefault)");
                sb.OpenBrace();
                sb.AppendLine($"var nullErr = new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(Errors.NullInput, \"Property '{p.Name}' of {info.TypeName} cannot be uninitialized.\");");
                if (!string.IsNullOrEmpty(info.CustomExceptionType))
                    sb.AppendLine($"throw new {info.CustomExceptionType}(nullErr.Message);");
                else
                    sb.AppendLine("throw new global::EricksonLopez.DomainPrimitives.DomainPrimitiveValidationException(nullErr);");
                sb.CloseBrace();
            }
        }
        sb.AppendLine("var error = global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError.None;");
        sb.AppendLine($"var instance = new {info.TypeName} {{ {assignments}, _isInitialized = true }};");
        sb.AppendLine("Validate(ref instance, ref error);");
        sb.AppendLine("if (error.IsError)");
        sb.OpenBrace();
        if (!string.IsNullOrEmpty(info.CustomExceptionType))
        {
            sb.AppendLine($"throw new {info.CustomExceptionType}(error.Message);");
        }
        else
        {
            sb.AppendLine("throw new global::EricksonLopez.DomainPrimitives.DomainPrimitiveValidationException(error);");
        }
        sb.CloseBrace();
        sb.AppendLine("return instance;");
        sb.CloseBrace();
        sb.AppendLine();

        // TryCreate(...)
        sb.AppendLine($"/// <summary>Attempts to create a validated <see cref=\"{info.TypeName}\"/> instance without throwing on invariant failure.</summary>");
        foreach (var p in info.Properties.Values)
        {
            sb.AppendLine($"/// <param name=\"{p.CamelCaseName}\">The value for the <see cref=\"{p.Name}\"/> component.</param>");
        }
        sb.AppendLine($"/// <param name=\"result\">When this method returns <see langword=\"true\"/>, contains the created <see cref=\"{info.TypeName}\"/>; otherwise, <see langword=\"default\"/>.</param>");
        sb.AppendLine("/// <param name=\"validationError\">When this method returns <see langword=\"false\"/>, contains the structured validation error; otherwise, <see cref=\"global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError.None\"/>.</param>");
        sb.AppendLine("/// <returns><see langword=\"true\"/> if all components passed validation; otherwise, <see langword=\"false\"/>.</returns>");
        sb.AppendLine("[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]");
        sb.AppendLine($"public static bool TryCreate({parameters}, out {info.TypeName} result, out global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError validationError)");
        sb.OpenBrace();
        foreach (var p in info.Properties.Values)
        {
            if (!p.IsNullable && !p.IsValueType)
            {
                sb.AppendLine($"if ({p.CamelCaseName} is null)");
                sb.OpenBrace();
                sb.AppendLine($"validationError = new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(Errors.NullInput, \"Property '{p.Name}' of {info.TypeName} cannot be null.\");");
                sb.AppendLine("result = default;");
                sb.AppendLine("return false;");
                sb.CloseBrace();
            }
            else if (!p.IsNullable && p.IsImmutableArray)
            {
                sb.AppendLine($"if ({p.CamelCaseName}.IsDefault)");
                sb.OpenBrace();
                sb.AppendLine($"validationError = new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(Errors.NullInput, \"Property '{p.Name}' of {info.TypeName} cannot be uninitialized.\");");
                sb.AppendLine("result = default;");
                sb.AppendLine("return false;");
                sb.CloseBrace();
            }
        }
        sb.AppendLine("validationError = global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError.None;");
        sb.AppendLine($"var instance = new {info.TypeName} {{ {assignments}, _isInitialized = true }};");
        sb.AppendLine("Validate(ref instance, ref validationError);");
        sb.AppendLine("if (validationError.IsError)");
        sb.OpenBrace();
        sb.AppendLine("result = default;");
        sb.AppendLine("return false;");
        sb.CloseBrace();
        sb.AppendLine("result = instance;");
        sb.AppendLine("return true;");
        sb.CloseBrace();
        sb.AppendLine();

        // ── Deconstruct ────────────────────────────────────────────────────────
        if (info.Properties.Length > 0)
        {
            var deconstructParams = string.Join(", ", info.Properties.Values.Select(p => $"out {p.TypeName} {p.CamelCaseName}"));
            sb.AppendLine($"/// <summary>Deconstructs this <see cref=\"{info.TypeName}\"/> instance into its constituent components.</summary>");
            foreach (var p in info.Properties.Values)
            {
                sb.AppendLine($"/// <param name=\"{p.CamelCaseName}\">When this method returns, receives the <see cref=\"{p.Name}\"/> component value.</param>");
            }
            sb.AppendLine("/// <exception cref=\"global::System.InvalidOperationException\">The instance is the uninitialized <see langword=\"default\"/> or invalid value.</exception>");
            sb.AppendLine($"public void Deconstruct({deconstructParams})");
            sb.OpenBrace();
            sb.AppendLine($"if (IsDefault) throw new global::System.InvalidOperationException(\"Cannot deconstruct a default or invalid instance of {info.TypeName}.\");");
            foreach (var p in info.Properties.Values)
            {
                sb.AppendLine($"{p.CamelCaseName} = {p.Name};");
            }
            sb.CloseBrace();
            sb.AppendLine();
        }
    }

    private static void GenerateParsing(SourceBuilder sb, ValueObjectTypeInfo info)
    {
        sb.AppendLine("// ─── Parsing (IParsable, ISpanParsable, IUtf8SpanParsable) ───────");
        sb.AppendLine();

        // Parse(string) — SEC-005 zero PII echo
        sb.AppendLine($"/// <summary>Parses a JSON string representation into a validated <see cref=\"{info.TypeName}\"/> using default rules.</summary>");
        sb.AppendLine("/// <param name=\"s\">The JSON object string representing the value object.</param>");
        sb.AppendLine($"/// <returns>A validated <see cref=\"{info.TypeName}\"/> instance.</returns>");
        sb.AppendLine("/// <exception cref=\"global::System.FormatException\"><paramref name=\"s\"/> is not valid JSON or fails domain validation.</exception>");
        sb.AppendLine($"public static {info.TypeName} Parse(string s) => Parse(s, null);");
        sb.AppendLine($"/// <summary>Parses a JSON string representation into a validated <see cref=\"{info.TypeName}\"/>.</summary>");
        sb.AppendLine("/// <param name=\"s\">The JSON object string representing the value object.</param>");
        sb.AppendLine("/// <param name=\"provider\">An optional format provider.</param>");
        sb.AppendLine($"/// <returns>A validated <see cref=\"{info.TypeName}\"/> instance.</returns>");
        sb.AppendLine("/// <exception cref=\"global::System.FormatException\"><paramref name=\"s\"/> is not valid JSON or fails domain validation.</exception>");
        sb.AppendLine($"public static {info.TypeName} Parse(string s, global::System.IFormatProvider? provider)");
        sb.OpenBrace();
        sb.AppendLine("if (TryParse(s, provider, out var result)) return result;");
        sb.AppendLine($"throw new global::System.FormatException(\"The input value is not valid for {info.TypeName}.\");");
        sb.CloseBrace();
        sb.AppendLine();

        // TryParse(string)
        sb.AppendLine($"/// <summary>Attempts to parse a JSON string representation into a validated <see cref=\"{info.TypeName}\"/>.</summary>");
        sb.AppendLine("/// <param name=\"s\">The JSON object string to parse, or <see langword=\"null\"/>.</param>");
        sb.AppendLine("/// <param name=\"provider\">An optional format provider.</param>");
        sb.AppendLine($"/// <param name=\"result\">When this method returns <see langword=\"true\"/>, contains the parsed <see cref=\"{info.TypeName}\"/>; otherwise, <see langword=\"default\"/>.</param>");
        sb.AppendLine("/// <returns><see langword=\"true\"/> if <paramref name=\"s\"/> was parsed and validated successfully; otherwise, <see langword=\"false\"/>.</returns>");
        sb.AppendLine($"public static bool TryParse([global::System.Diagnostics.CodeAnalysis.NotNullWhen(true)] string? s, global::System.IFormatProvider? provider, out {info.TypeName} result)");
        sb.OpenBrace();
        sb.AppendLine("if (string.IsNullOrWhiteSpace(s) || s.Length > 65536 || s == \"null\")");
        sb.OpenBrace();
        sb.AppendLine("result = default;");
        sb.AppendLine("return false;");
        sb.CloseBrace();
        sb.AppendLine("try");
        sb.OpenBrace();
        sb.AppendLine("var bytes = global::System.Text.Encoding.UTF8.GetBytes(s);");
        sb.AppendLine("var reader = new global::System.Text.Json.Utf8JsonReader(bytes);");
        sb.AppendLine("reader.Read();");
        sb.AppendLine($"var converter = new {info.TypeName}JsonConverter();");
        sb.AppendLine($"var obj = converter.Read(ref reader, typeof({info.TypeName}), null!);");
        sb.AppendLine("var err = global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError.None;");
        sb.AppendLine("Validate(ref obj, ref err);");
        sb.AppendLine("if (err.IsError || obj.IsDefault)");
        sb.OpenBrace();
        sb.AppendLine("result = default;");
        sb.AppendLine("return false;");
        sb.CloseBrace();
        sb.AppendLine("result = obj;");
        sb.AppendLine("return true;");
        sb.CloseBrace();
        sb.AppendLine("catch");
        sb.OpenBrace();
        sb.AppendLine("result = default;");
        sb.AppendLine("return false;");
        sb.CloseBrace();
        sb.CloseBrace();
        sb.AppendLine();

        // Parse(ReadOnlySpan<char>)
        sb.AppendLine($"/// <summary>Parses a JSON character span into a validated <see cref=\"{info.TypeName}\"/>.</summary>");
        sb.AppendLine("/// <param name=\"s\">The JSON character span representing the value object.</param>");
        sb.AppendLine("/// <param name=\"provider\">An optional format provider.</param>");
        sb.AppendLine($"/// <returns>A validated <see cref=\"{info.TypeName}\"/> instance.</returns>");
        sb.AppendLine("/// <exception cref=\"global::System.FormatException\"><paramref name=\"s\"/> is not valid JSON or fails domain validation.</exception>");
        sb.AppendLine($"public static {info.TypeName} Parse(global::System.ReadOnlySpan<char> s, global::System.IFormatProvider? provider = null)");
        sb.OpenBrace();
        sb.AppendLine($"if (TryParse(s, provider, out var result)) return result;");
        sb.AppendLine("throw new global::System.FormatException(\"The span value is not valid.\");");
        sb.CloseBrace();
        sb.AppendLine();

        // TryParse(ReadOnlySpan<char>)
        sb.AppendLine($"/// <summary>Attempts to parse a JSON character span into a validated <see cref=\"{info.TypeName}\"/>.</summary>");
        sb.AppendLine("/// <param name=\"s\">The JSON character span to parse.</param>");
        sb.AppendLine("/// <param name=\"provider\">An optional format provider.</param>");
        sb.AppendLine($"/// <param name=\"result\">When this method returns <see langword=\"true\"/>, contains the parsed <see cref=\"{info.TypeName}\"/>; otherwise, <see langword=\"default\"/>.</param>");
        sb.AppendLine("/// <returns><see langword=\"true\"/> if <paramref name=\"s\"/> was parsed and validated successfully; otherwise, <see langword=\"false\"/>.</returns>");
        sb.AppendLine($"public static bool TryParse(global::System.ReadOnlySpan<char> s, global::System.IFormatProvider? provider, out {info.TypeName} result)");
        sb.OpenBrace();
        sb.AppendLine("if (s.IsEmpty || s.Length > 65536 || global::System.MemoryExtensions.IsWhiteSpace(s) || global::System.MemoryExtensions.SequenceEqual(s, global::System.MemoryExtensions.AsSpan(\"null\")))");
        sb.OpenBrace();
        sb.AppendLine("result = default;");
        sb.AppendLine("return false;");
        sb.CloseBrace();
        sb.AppendLine("return TryParse(s.ToString(), provider, out result);");
        sb.CloseBrace();
        sb.AppendLine();

        // Parse(ReadOnlySpan<byte>) — UTF-8
        sb.AppendLine("#if NET8_0_OR_GREATER");
        sb.AppendLine($"/// <summary>Parses a UTF-8 JSON byte span into a validated <see cref=\"{info.TypeName}\"/>.</summary>");
        sb.AppendLine("/// <param name=\"utf8Text\">The UTF-8 encoded JSON byte span representing the value object.</param>");
        sb.AppendLine("/// <param name=\"provider\">An optional format provider.</param>");
        sb.AppendLine($"/// <returns>A validated <see cref=\"{info.TypeName}\"/> instance.</returns>");
        sb.AppendLine("/// <exception cref=\"global::System.FormatException\"><paramref name=\"utf8Text\"/> is not valid UTF-8 JSON or fails domain validation.</exception>");
        sb.AppendLine($"public static {info.TypeName} Parse(global::System.ReadOnlySpan<byte> utf8Text, global::System.IFormatProvider? provider = null)");
        sb.OpenBrace();
        sb.AppendLine($"if (TryParse(utf8Text, provider, out var result)) return result;");
        sb.AppendLine("throw new global::System.FormatException(\"The UTF-8 span value is not valid.\");");
        sb.CloseBrace();
        sb.AppendLine();

        // TryParse(ReadOnlySpan<byte>) — UTF-8
        sb.AppendLine($"/// <summary>Attempts to parse a UTF-8 JSON byte span into a validated <see cref=\"{info.TypeName}\"/>.</summary>");
        sb.AppendLine("/// <param name=\"utf8Text\">The UTF-8 encoded JSON byte span to parse.</param>");
        sb.AppendLine("/// <param name=\"provider\">An optional format provider.</param>");
        sb.AppendLine($"/// <param name=\"result\">When this method returns <see langword=\"true\"/>, contains the parsed <see cref=\"{info.TypeName}\"/>; otherwise, <see langword=\"default\"/>.</param>");
        sb.AppendLine("/// <returns><see langword=\"true\"/> if <paramref name=\"utf8Text\"/> was parsed and validated successfully; otherwise, <see langword=\"false\"/>.</returns>");
        sb.AppendLine($"public static bool TryParse(global::System.ReadOnlySpan<byte> utf8Text, global::System.IFormatProvider? provider, out {info.TypeName} result)");
        sb.OpenBrace();
        sb.AppendLine("if (utf8Text.IsEmpty || utf8Text.Length > 65536 || !global::System.Text.Unicode.Utf8.IsValid(utf8Text) || (utf8Text.Length == 4 && utf8Text[0] == (byte)'n' && utf8Text[1] == (byte)'u' && utf8Text[2] == (byte)'l' && utf8Text[3] == (byte)'l'))");
        sb.OpenBrace();
        sb.AppendLine("result = default;");
        sb.AppendLine("return false;");
        sb.CloseBrace();
        sb.AppendLine("try");
        sb.OpenBrace();
        sb.AppendLine("var reader = new global::System.Text.Json.Utf8JsonReader(utf8Text);");
        sb.AppendLine("reader.Read();");
        sb.AppendLine($"var converter = new {info.TypeName}JsonConverter();");
        sb.AppendLine($"var obj = converter.Read(ref reader, typeof({info.TypeName}), null!);");
        sb.AppendLine("var err = global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError.None;");
        sb.AppendLine("Validate(ref obj, ref err);");
        sb.AppendLine("if (err.IsError || obj.IsDefault)");
        sb.OpenBrace();
        sb.AppendLine("result = default;");
        sb.AppendLine("return false;");
        sb.CloseBrace();
        sb.AppendLine("result = obj;");
        sb.AppendLine("return true;");
        sb.CloseBrace();
        sb.AppendLine("catch");
        sb.OpenBrace();
        sb.AppendLine("result = default;");
        sb.AppendLine("return false;");
        sb.CloseBrace();
        sb.CloseBrace();
        sb.AppendLine("#endif");
        sb.AppendLine();
    }

    private static void GenerateFormatting(SourceBuilder sb, ValueObjectTypeInfo info)
    {
        sb.AppendLine("// ─── Formatting (IFormattable, ISpanFormattable, IUtf8SpanFormattable) ───");
        sb.AppendLine();

        // ToString()
        sb.AppendLine("/// <summary>Returns a human-readable representation of this value object.</summary>");
        sb.AppendLine("public override string ToString()");
        sb.OpenBrace();

        if (info.Properties.Length == 0)
        {
            sb.AppendLine($"return \"{info.TypeName} {{ }}\";");
        }
        else if (info.Properties.Length <= 3)
        {
            // Inline concatenation for small VOs — avoids StringBuilder heap allocation
            var parts = string.Join(" + \", \" + ", info.Properties.Values.Select(p =>
                p.IsValueType && !p.IsNullable
                    ? $"\"{p.Name} = \" + {p.Name}.ToString()"
                    : $"\"{p.Name} = \" + ({p.Name}?.ToString() ?? \"null\")"));
            sb.AppendLine($"return \"{info.TypeName} {{ \" + {parts} + \" }}\";");
        }
        else
        {
            // StringBuilder for larger VOs to avoid excessive string concatenation allocations
            sb.AppendLine("var buf = new global::System.Text.StringBuilder();");
            sb.AppendLine($"buf.Append(\"{info.TypeName} {{ \");");
            bool first = true;
            foreach (var p in info.Properties.Values)
            {
                if (!first) sb.AppendLine("buf.Append(\", \");");
                sb.AppendLine($"buf.Append(\"{p.Name} = \");");
                sb.AppendLine($"buf.Append({p.Name});");
                first = false;
            }
            sb.AppendLine("buf.Append(\" }\");");
            sb.AppendLine("return buf.ToString();");
        }

        sb.CloseBrace();
        sb.AppendLine();

        // IFormattable.ToString(string?, IFormatProvider?)
        sb.AppendLine("/// <inheritdoc/>");
        sb.AppendLine("public string ToString(string? format, global::System.IFormatProvider? formatProvider) => ToString();");
        sb.AppendLine();

        // ISpanFormattable.TryFormat
        sb.AppendLine("/// <inheritdoc/>");
        sb.AppendLine("public bool TryFormat(global::System.Span<char> destination, out int charsWritten, global::System.ReadOnlySpan<char> format = default, global::System.IFormatProvider? provider = null)");
        sb.OpenBrace();
        sb.AppendLine("var str = ToString();");
        sb.AppendLine("var span = global::System.MemoryExtensions.AsSpan(str);");
        sb.AppendLine("if (span.TryCopyTo(destination))");
        sb.OpenBrace();
        sb.AppendLine("charsWritten = span.Length;");
        sb.AppendLine("return true;");
        sb.CloseBrace();
        sb.AppendLine("charsWritten = 0;");
        sb.AppendLine("return false;");
        sb.CloseBrace();
        sb.AppendLine();

        // IUtf8SpanFormattable.TryFormat
        sb.AppendLine("#if NET8_0_OR_GREATER");
        sb.AppendLine("/// <inheritdoc/>");
        sb.AppendLine("public bool TryFormat(global::System.Span<byte> utf8Destination, out int bytesWritten, global::System.ReadOnlySpan<char> format = default, global::System.IFormatProvider? provider = null)");
        sb.OpenBrace();
        sb.AppendLine("var str = ToString();");
        sb.AppendLine("return global::System.Text.Encoding.UTF8.TryGetBytes(global::System.MemoryExtensions.AsSpan(str), utf8Destination, out bytesWritten);");
        sb.CloseBrace();
        sb.AppendLine("#endif");
        sb.AppendLine();
    }

    private static void GenerateTypeConverter(SourceBuilder sb, ValueObjectTypeInfo info)
    {
        sb.AppendLine("// ─── TypeConverter (ASP.NET / WinForms model binding) ─────────────────");
        sb.AppendLine();
        sb.AppendLine($"private sealed class {info.TypeName}TypeConverter : global::System.ComponentModel.TypeConverter");
        sb.OpenBrace();

        // CanConvertFrom
        sb.AppendLine("public override bool CanConvertFrom(global::System.ComponentModel.ITypeDescriptorContext? context, global::System.Type sourceType)");
        sb.OpenBrace();
        sb.AppendLine("return sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);");
        sb.CloseBrace();
        sb.AppendLine();

        // ConvertFrom
        sb.AppendLine("public override object? ConvertFrom(global::System.ComponentModel.ITypeDescriptorContext? context, global::System.Globalization.CultureInfo? culture, object value)");
        sb.OpenBrace();
        sb.AppendLine("if (value is string s)");
        sb.OpenBrace();
        sb.AppendLine("if (TryParse(s, culture, out var parsed))");
        sb.AppendLine("    return parsed;");
        sb.AppendLine("return base.ConvertFrom(context, culture, value);");
        sb.CloseBrace();
        sb.AppendLine("return base.ConvertFrom(context, culture, value);");
        sb.CloseBrace();
        sb.AppendLine();

        // CanConvertTo
        sb.AppendLine("public override bool CanConvertTo(global::System.ComponentModel.ITypeDescriptorContext? context, global::System.Type? destinationType)");
        sb.OpenBrace();
        sb.AppendLine("return destinationType == typeof(string) || base.CanConvertTo(context, destinationType);");
        sb.CloseBrace();
        sb.AppendLine();

        // ConvertTo (ValueObject → string via ToString)
        sb.AppendLine("public override object? ConvertTo(global::System.ComponentModel.ITypeDescriptorContext? context, global::System.Globalization.CultureInfo? culture, object? value, global::System.Type destinationType)");
        sb.OpenBrace();
        sb.AppendLine($"if (value is {info.TypeName} vo && destinationType == typeof(string))");
        sb.OpenBrace();
        sb.AppendLine("return vo.ToString();");
        sb.CloseBrace();
        sb.AppendLine("return base.ConvertTo(context, culture, value, destinationType);");
        sb.CloseBrace();

        sb.CloseBrace();
        sb.AppendLine();
    }

    private static void GenerateJsonConverter(SourceBuilder sb, ValueObjectTypeInfo info)
    {
        sb.AppendLine("// ─── JSON Serialization ───────────────────────────────────────────────");
        sb.AppendLine();
        sb.AppendLine("/// <summary>Provides a <c>System.Text.Json</c> converter for <see cref=\"" + info.TypeName + "\"/>.</summary>");
        sb.AppendLine("[global::System.ComponentModel.EditorBrowsable(global::System.ComponentModel.EditorBrowsableState.Never)]");
        sb.AppendLine($"public sealed class {info.TypeName}JsonConverter : global::System.Text.Json.Serialization.JsonConverter<{info.TypeName}>");
        sb.OpenBrace();
        if (info.Properties.Values.Any(static p => p.TypeName.TrimEnd('?').Replace("global::", "") is "string" or "System.String"))
        {
            sb.AppendLine("private static string? ReadBoundedString(ref global::System.Text.Json.Utf8JsonReader reader)");
            sb.OpenBrace();
            sb.AppendLine("if (reader.TokenType == global::System.Text.Json.JsonTokenType.Null) return null;");
            sb.AppendLine("var s = reader.GetString();");
            sb.AppendLine("if (s is not null && s.Length > 4096)");
            sb.AppendLine("    throw new global::System.Text.Json.JsonException(\"String property exceeds 4096-character security limit.\");");
            sb.AppendLine("return s;");
            sb.CloseBrace();
            sb.AppendLine();
        }

        // Read
        sb.AppendLine($"/// <summary>Reads and validates a <see cref=\"{info.TypeName}\"/> object from JSON.</summary>");
        sb.AppendLine("/// <param name=\"reader\">The <see cref=\"global::System.Text.Json.Utf8JsonReader\"/> to read from.</param>");
        sb.AppendLine("/// <param name=\"typeToConvert\">The target type to convert.</param>");
        sb.AppendLine("/// <param name=\"options\">The serializer options in effect.</param>");
        sb.AppendLine($"/// <returns>The deserialized <see cref=\"{info.TypeName}\"/> instance, or <see langword=\"default\"/> for JSON <c>null</c>.</returns>");
        sb.AppendLine("/// <exception cref=\"global::System.Text.Json.JsonException\">The JSON payload is malformed, missing required fields, or fails domain validation.</exception>");
        sb.AppendLine($"public override {info.TypeName} Read(ref global::System.Text.Json.Utf8JsonReader reader, global::System.Type typeToConvert, global::System.Text.Json.JsonSerializerOptions options)");
        sb.OpenBrace();
        sb.AppendLine("if (reader.TokenType == global::System.Text.Json.JsonTokenType.Null)");
        sb.AppendLine("    return default;");
        sb.AppendLine("if (reader.TokenType != global::System.Text.Json.JsonTokenType.StartObject)");
        sb.AppendLine($"    throw new global::System.Text.Json.JsonException(\"Expected StartObject token for {info.TypeName}.\");");
        sb.AppendLine();

        foreach (var p in info.Properties.Values)
        {
            var declType = p.TypeName.EndsWith("?", global::System.StringComparison.Ordinal) ? p.TypeName : $"{p.TypeName}?";
            sb.AppendLine($"{declType} {p.CamelCaseName}Value = default;");
            sb.AppendLine($"bool {p.CamelCaseName}Set = false;");
        }

        sb.AppendLine("while (reader.Read())");
        sb.OpenBrace();
        sb.AppendLine("if (reader.TokenType == global::System.Text.Json.JsonTokenType.EndObject)");
        sb.AppendLine("    break;");
        sb.AppendLine("if (reader.TokenType != global::System.Text.Json.JsonTokenType.PropertyName)");
        sb.AppendLine("    throw new global::System.Text.Json.JsonException(\"Expected PropertyName token.\");");
        sb.AppendLine();
        sb.AppendLine("var propName = reader.GetString();");
        sb.AppendLine("reader.Read();");
        sb.AppendLine();

        bool first = true;
        foreach (var p in info.Properties.Values)
        {
            var ifElse = first ? "if" : "else if";
            first = false;
            sb.AppendLine($"{ifElse} (string.Equals(propName, \"{p.Name}\", global::System.StringComparison.OrdinalIgnoreCase) || string.Equals(propName, \"{p.CamelCaseName}\", global::System.StringComparison.OrdinalIgnoreCase))");
            sb.OpenBrace();
            sb.AppendLine($"{p.CamelCaseName}Value = {GeneratePropertyReader(p)};");
            sb.AppendLine($"{p.CamelCaseName}Set = true;");
            sb.CloseBrace();
        }
        if (!first)
        {
            sb.AppendLine("else");
            sb.OpenBrace();
            sb.AppendLine("reader.Skip();");
            sb.CloseBrace();
        }

        sb.CloseBrace(); // end while
        sb.AppendLine();

        foreach (var p in info.Properties.Values)
        {
            if (!p.IsNullable)
            {
                sb.AppendLine($"if (!{p.CamelCaseName}Set || {p.CamelCaseName}Value is null)");
                sb.AppendLine($"    throw new global::System.Text.Json.JsonException(\"Required property '{p.Name}' was missing or null in JSON object for {info.TypeName}.\");");
            }
        }
        sb.AppendLine();

        if (info.Properties.Length > 0)
        {
            var args = string.Join(", ", info.Properties.Values.Select(p =>
                p.IsValueType && !p.IsNullable
                    ? $"{p.CamelCaseName}Value.GetValueOrDefault()"
                    : $"{p.CamelCaseName}Value!"));
            sb.AppendLine($"if (!TryCreate({args}, out var createdVo, out var voError))");
            sb.AppendLine("    throw new global::System.Text.Json.JsonException(voError.Message);");
            sb.AppendLine("return createdVo;");
        }
        else
        {
            sb.AppendLine($"return default;");
        }
        sb.CloseBrace();
        sb.AppendLine();

        // Write
        sb.AppendLine($"/// <summary>Writes the JSON representation of <paramref name=\"value\"/> to <paramref name=\"writer\"/>, or writes JSON <c>null</c> when <c>IsDefault</c> is <see langword=\"true\"/>.</summary>");
        sb.AppendLine("/// <param name=\"writer\">The <see cref=\"global::System.Text.Json.Utf8JsonWriter\"/> to write to.</param>");
        sb.AppendLine($"/// <param name=\"value\">The <see cref=\"{info.TypeName}\"/> instance to serialize.</param>");
        sb.AppendLine("/// <param name=\"options\">The serializer options in effect.</param>");
        sb.AppendLine($"public override void Write(global::System.Text.Json.Utf8JsonWriter writer, {info.TypeName} value, global::System.Text.Json.JsonSerializerOptions options)");
        sb.OpenBrace();
        sb.AppendLine("if (value.IsDefault)");
        sb.OpenBrace();
        sb.AppendLine("writer.WriteNullValue();");
        sb.AppendLine("return;");
        sb.CloseBrace();
        sb.AppendLine("writer.WriteStartObject();");
        foreach (var p in info.Properties.Values)
        {
            sb.AppendLine($"writer.WritePropertyName(\"{p.CamelCaseName}\");");
            sb.AppendLine(GeneratePropertyWriter(p));
        }
        sb.AppendLine("writer.WriteEndObject();");
        sb.CloseBrace();

        sb.CloseBrace();
        sb.AppendLine();
    }

    private static string GeneratePropertyReader(ValueObjectPropertyInfo p)
    {
        var rawType = p.TypeName.TrimEnd('?').Replace("global::", "");
        var isNullable = p.IsNullable;

        return rawType switch
        {
            "string" or "System.String" => "ReadBoundedString(ref reader)",
            "int" or "System.Int32" => isNullable
                ? "(reader.TokenType == global::System.Text.Json.JsonTokenType.Null ? (int?)null : reader.GetInt32())"
                : "reader.GetInt32()",
            "long" or "System.Int64" => isNullable
                ? "(reader.TokenType == global::System.Text.Json.JsonTokenType.Null ? (long?)null : reader.GetInt64())"
                : "reader.GetInt64()",
            "short" or "System.Int16" => isNullable
                ? "(reader.TokenType == global::System.Text.Json.JsonTokenType.Null ? (short?)null : reader.GetInt16())"
                : "reader.GetInt16()",
            "byte" or "System.Byte" => isNullable
                ? "(reader.TokenType == global::System.Text.Json.JsonTokenType.Null ? (byte?)null : reader.GetByte())"
                : "reader.GetByte()",
            "uint" or "System.UInt32" => isNullable
                ? "(reader.TokenType == global::System.Text.Json.JsonTokenType.Null ? (uint?)null : reader.GetUInt32())"
                : "reader.GetUInt32()",
            "ulong" or "System.UInt64" => isNullable
                ? "(reader.TokenType == global::System.Text.Json.JsonTokenType.Null ? (ulong?)null : reader.GetUInt64())"
                : "reader.GetUInt64()",
            "ushort" or "System.UInt16" => isNullable
                ? "(reader.TokenType == global::System.Text.Json.JsonTokenType.Null ? (ushort?)null : reader.GetUInt16())"
                : "reader.GetUInt16()",
            "sbyte" or "System.SByte" => isNullable
                ? "(reader.TokenType == global::System.Text.Json.JsonTokenType.Null ? (sbyte?)null : reader.GetSByte())"
                : "reader.GetSByte()",
            "float" or "System.Single" => isNullable
                ? "(reader.TokenType == global::System.Text.Json.JsonTokenType.Null ? (float?)null : reader.GetSingle())"
                : "reader.GetSingle()",
            "double" or "System.Double" => isNullable
                ? "(reader.TokenType == global::System.Text.Json.JsonTokenType.Null ? (double?)null : reader.GetDouble())"
                : "reader.GetDouble()",
            "decimal" or "System.Decimal" => isNullable
                ? "(reader.TokenType == global::System.Text.Json.JsonTokenType.Null ? (decimal?)null : reader.GetDecimal())"
                : "reader.GetDecimal()",
            "bool" or "System.Boolean" => isNullable
                ? "(reader.TokenType == global::System.Text.Json.JsonTokenType.Null ? (bool?)null : reader.GetBoolean())"
                : "reader.GetBoolean()",
            "Guid" or "System.Guid" => isNullable
                ? "(reader.TokenType == global::System.Text.Json.JsonTokenType.Null ? (global::System.Guid?)null : reader.GetGuid())"
                : "reader.GetGuid()",
            "DateTime" or "System.DateTime" => isNullable
                ? "(reader.TokenType == global::System.Text.Json.JsonTokenType.Null ? (global::System.DateTime?)null : reader.GetDateTime())"
                : "reader.GetDateTime()",
            "DateTimeOffset" or "System.DateTimeOffset" => isNullable
                ? "(reader.TokenType == global::System.Text.Json.JsonTokenType.Null ? (global::System.DateTimeOffset?)null : reader.GetDateTimeOffset())"
                : "reader.GetDateTimeOffset()",
            "DateOnly" or "System.DateOnly" => isNullable
                ? "(reader.TokenType == global::System.Text.Json.JsonTokenType.Null ? (global::System.DateOnly?)null : global::System.DateOnly.Parse(reader.GetString()!, global::System.Globalization.CultureInfo.InvariantCulture))"
                : "global::System.DateOnly.Parse(reader.GetString()!, global::System.Globalization.CultureInfo.InvariantCulture)",
            "TimeOnly" or "System.TimeOnly" => isNullable
                ? "(reader.TokenType == global::System.Text.Json.JsonTokenType.Null ? (global::System.TimeOnly?)null : global::System.TimeOnly.Parse(reader.GetString()!, global::System.Globalization.CultureInfo.InvariantCulture))"
                : "global::System.TimeOnly.Parse(reader.GetString()!, global::System.Globalization.CultureInfo.InvariantCulture)",
            _ => GenerateCustomOrPrimitiveReader(p)
        };
    }

    private static string GeneratePropertyWriter(ValueObjectPropertyInfo p)
    {
        var rawType = p.TypeName.TrimEnd('?').Replace("global::", "");
        var propAccess = $"value.{p.Name}";
        var isNullable = p.IsNullable;

        return rawType switch
        {
            "string" or "System.String" =>
                isNullable
                    ? $"if ({propAccess} is null) writer.WriteNullValue(); else writer.WriteStringValue({propAccess});"
                    : $"writer.WriteStringValue({propAccess});",
            "int" or "long" or "short" or "byte" or "uint" or "ulong" or "ushort" or "sbyte"
                or "System.Int32" or "System.Int64" or "System.Int16" or "System.Byte" or "System.UInt32" or "System.UInt64" or "System.UInt16" or "System.SByte" =>
                isNullable
                    ? $"if ({propAccess}.HasValue) writer.WriteNumberValue({propAccess}.Value); else writer.WriteNullValue();"
                    : $"writer.WriteNumberValue({propAccess});",
            "float" or "double" or "decimal"
                or "System.Single" or "System.Double" or "System.Decimal" =>
                isNullable
                    ? $"if ({propAccess}.HasValue) writer.WriteNumberValue({propAccess}.Value); else writer.WriteNullValue();"
                    : $"writer.WriteNumberValue({propAccess});",
            "bool" or "System.Boolean" =>
                isNullable
                    ? $"if ({propAccess}.HasValue) writer.WriteBooleanValue({propAccess}.Value); else writer.WriteNullValue();"
                    : $"writer.WriteBooleanValue({propAccess});",
            "Guid" or "System.Guid" =>
                isNullable
                    ? $"if ({propAccess}.HasValue) writer.WriteStringValue({propAccess}.Value); else writer.WriteNullValue();"
                    : $"writer.WriteStringValue({propAccess});",
            "DateTime" or "System.DateTime"
                or "DateTimeOffset" or "System.DateTimeOffset" =>
                isNullable
                    ? $"if ({propAccess}.HasValue) writer.WriteStringValue({propAccess}.Value); else writer.WriteNullValue();"
                    : $"writer.WriteStringValue({propAccess});",
            "DateOnly" or "System.DateOnly"
                or "TimeOnly" or "System.TimeOnly" =>
                isNullable
                    ? $"if ({propAccess}.HasValue) writer.WriteStringValue({propAccess}.Value.ToString(\"O\", global::System.Globalization.CultureInfo.InvariantCulture)); else writer.WriteNullValue();"
                    : $"writer.WriteStringValue({propAccess}.ToString(\"O\", global::System.Globalization.CultureInfo.InvariantCulture));",
            _ => $"((global::System.Text.Json.Serialization.JsonConverter<{p.TypeName}>)options.GetConverter(typeof({p.TypeName}))).Write(writer, {propAccess}, options);"
        };
    }

    private static string GenerateCustomOrPrimitiveReader(ValueObjectPropertyInfo p)
    {
        if (!p.IsParsable)
        {
            return $"((global::System.Text.Json.Serialization.JsonConverter<{p.TypeName}>)options.GetConverter(typeof({p.TypeName}))).Read(ref reader, typeof({p.TypeName}), options)";
        }

        var underlying = p.TypeName.TrimEnd('?');
        var nullBranch = p.IsNullable ? $"({p.TypeName})default" : $"throw new global::System.Text.Json.JsonException(\"Property '{p.Name}' cannot be null.\")";
        return $"(options is not null ? ((global::System.Text.Json.Serialization.JsonConverter<{p.TypeName}>)options.GetConverter(typeof({p.TypeName}))).Read(ref reader, typeof({p.TypeName}), options) : (reader.TokenType == global::System.Text.Json.JsonTokenType.Null ? {nullBranch} : ({underlying}.TryParse(reader.TokenType == global::System.Text.Json.JsonTokenType.String ? reader.GetString() : global::System.Text.Encoding.UTF8.GetString(reader.ValueSpan), global::System.Globalization.CultureInfo.InvariantCulture, out var __{p.CamelCaseName}Parsed) ? ({p.TypeName})__{p.CamelCaseName}Parsed : throw new global::System.Text.Json.JsonException(\"Invalid value for property '{p.Name}'.\"))))";
    }

    private static void GenerateSequenceEquality(SourceBuilder sb, ValueObjectTypeInfo info)
    {
        if (!info.Properties.Values.Any(static p => p.IsEnumerableSequence))
            return;

        sb.AppendLine("/// <inheritdoc/>");
        sb.AppendLine($"public bool Equals({info.TypeName} other)");
        sb.OpenBrace();
        sb.AppendLine("if (_isInitialized != other._isInitialized) return false;");
        foreach (var p in info.Properties.Values)
        {
            if (p.IsImmutableArray)
            {
                sb.AppendLine($"if ({p.Name}.IsDefault != other.{p.Name}.IsDefault) return false;");
                sb.AppendLine($"if (!{p.Name}.IsDefault && !global::System.MemoryExtensions.SequenceEqual({p.Name}.AsSpan(), other.{p.Name}.AsSpan())) return false;");
            }
            else if (p.IsEnumerableSequence)
            {
                sb.AppendLine($"if (!ReferenceEquals({p.Name}, other.{p.Name}))");
                sb.OpenBrace();
                sb.AppendLine($"if ({p.Name} is null || other.{p.Name} is null || !global::System.Linq.Enumerable.SequenceEqual({p.Name}, other.{p.Name})) return false;");
                sb.CloseBrace();
            }
            else
            {
                sb.AppendLine($"if (!global::System.Collections.Generic.EqualityComparer<{p.TypeName}>.Default.Equals({p.Name}, other.{p.Name})) return false;");
            }
        }
        sb.AppendLine("return true;");
        sb.CloseBrace();
        sb.AppendLine();

        sb.AppendLine("/// <inheritdoc/>");
        sb.AppendLine("public override int GetHashCode()");
        sb.OpenBrace();
        sb.AppendLine("var hc = new global::System.HashCode();");
        sb.AppendLine("hc.Add(_isInitialized);");
        foreach (var p in info.Properties.Values)
        {
            if (p.IsImmutableArray)
            {
                sb.AppendLine($"if (!{p.Name}.IsDefault) {{ foreach (var __item in {p.Name}) hc.Add(__item); }}");
            }
            else if (p.IsEnumerableSequence)
            {
                sb.AppendLine($"if ({p.Name} is not null) {{ foreach (var __item in {p.Name}) hc.Add(__item); }}");
            }
            else
            {
                sb.AppendLine($"hc.Add({p.Name});");
            }
        }
        sb.AppendLine("return hc.ToHashCode();");
        sb.CloseBrace();
        sb.AppendLine();
    }
}
