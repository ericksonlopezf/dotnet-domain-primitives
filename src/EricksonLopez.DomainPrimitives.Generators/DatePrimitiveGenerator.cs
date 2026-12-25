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

[Generator(LanguageNames.CSharp)]
internal sealed class DatePrimitiveGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var provider = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (node, ct) =>
                    EricksonLopez.DomainPrimitives.Generators.Shared.GeneratorShared.IsReadonlyRecordStruct(node, ct) &&
                    ((RecordDeclarationSyntax)node).AttributeLists.Count > 0,
                transform: static (ctx, ct) =>
                    ExtractTypeInfo(ctx.SemanticModel, (RecordDeclarationSyntax)ctx.Node, ct))
            .Where(static info => info is not null)
            .Select(static (info, _) => info!);

        context.RegisterSourceOutput(provider, static (spc, info) =>
        {
            var source = GenerateDatePrimitive(info);
            var hintName = EricksonLopez.DomainPrimitives.Internal.GeneratorSharedCatalog.BuildHintName(info.Namespace, info.ContainingTypes.Values, info.TypeName);
            spc.AddSource(hintName, source);
        });
    }

    internal static DatePrimitiveTypeInfo? ExtractTypeInfo(
        SemanticModel semanticModel,
        RecordDeclarationSyntax recordSyntax,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var typeSymbol = (INamedTypeSymbol)semanticModel.GetDeclaredSymbol(recordSyntax, ct)!;

        var attributes = typeSymbol.GetAttributes();

        string? domainShortcut = null;
        bool hasDatePrimitive = false;

        string kind = "DateOnly";
        bool pastOnly = false;
        bool futureOnly = false;
        int? maxAge = null;
        bool allowWeekends = true;
        var customValidators = ImmutableArray.CreateBuilder<string>();

        foreach (var attr in attributes)
        {
            var attrName = attr.AttributeClass?.Name;
            if (attr.AttributeClass is { IsGenericType: true } customAc &&
                customAc.OriginalDefinition.Name == "CustomValidatorAttribute")
            {
                var attrNs = attr.AttributeClass?.ContainingNamespace?.ToDisplayString();
                if (attrNs != null && attrNs.StartsWith("EricksonLopez.DomainPrimitives", StringComparison.Ordinal) && customAc.TypeArguments.Length > 0)
                {
                    customValidators.Add(customAc.TypeArguments[0].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat));
                }
            }
            if (attrName == "BirthDateAttribute") domainShortcut = "BirthDate";
            else if (attrName == "ExpirationDateAttribute") domainShortcut = "ExpirationDate";
            else if (attrName == "BusinessDateAttribute") domainShortcut = "BusinessDate";
            else if (attrName == "FiscalYearAttribute") domainShortcut = "FiscalYear";
            else if (attrName == "MonthAttribute") domainShortcut = "Month";
            else if (attrName == "QuarterAttribute") domainShortcut = "Quarter";
            else if (attrName == "WeekAttribute") domainShortcut = "Week";
            else if (attrName == "DateRangeAttribute") domainShortcut = "DateRange";
            else if (attrName == "TimeRangeAttribute") domainShortcut = "TimeRange";
            else if (attrName == "DatePrimitiveAttribute")
            {
                hasDatePrimitive = true;
                foreach (var named in attr.NamedArguments)
                {
                    if (named.Key == "Kind" && named.Value.Value is int kindInt)
                    {
                        kind = kindInt switch
                        {
                            0 => "DateOnly",
                            1 => "DateTime",
                            2 => "DateTimeOffset",
                            3 => "TimeOnly",
                            _ => "DateOnly"
                        };
                    }
                    else if (named.Key == "PastOnly" && named.Value.Value is bool po) pastOnly = po;
                    else if (named.Key == "FutureOnly" && named.Value.Value is bool fo) futureOnly = fo;
                }
            }
        }

        if (!hasDatePrimitive && domainShortcut is null)
            return null;

        int? minYear = null;
        bool isoWeekNumbering = true;

        if (domainShortcut == "BirthDate")
        {
            kind = "DateOnly";
            pastOnly = true;
            maxAge = 150;
            foreach (var attr in attributes)
            {
                if (attr.AttributeClass?.Name == "BirthDateAttribute")
                {
                    foreach (var named in attr.NamedArguments)
                    {
                        if (named.Key == "MaxAge" && named.Value.Value is int ma) maxAge = ma;
                    }
                }
            }
        }
        else if (domainShortcut == "ExpirationDate")
        {
            kind = "DateOnly";
            futureOnly = true;
        }
        else if (domainShortcut == "TimeRange")
        {
            kind = "TimeOnly";
        }
        else if (domainShortcut == "BusinessDate")
        {
            kind = "DateOnly";
            allowWeekends = false;
            foreach (var attr in attributes)
            {
                if (attr.AttributeClass?.Name == "BusinessDateAttribute")
                {
                    foreach (var named in attr.NamedArguments)
                    {
                        if (named.Key == "AllowWeekends" && named.Value.Value is bool aw) allowWeekends = aw;
                    }
                }
            }
        }
        else if (domainShortcut == "FiscalYear")
        {
            kind = "DateOnly";
            minYear = 1900;
            foreach (var attr in attributes)
            {
                if (attr.AttributeClass?.Name == "FiscalYearAttribute")
                {
                    foreach (var named in attr.NamedArguments)
                    {
                        if (named.Key == "MinYear" && named.Value.Value is int my) minYear = my;
                    }
                }
            }
        }
        else if (domainShortcut == "Week")
        {
            kind = "DateOnly";
            foreach (var attr in attributes)
            {
                if (attr.AttributeClass?.Name == "WeekAttribute")
                {
                    foreach (var named in attr.NamedArguments)
                    {
                        if (named.Key == "IsoWeekNumbering" && named.Value.Value is bool iso) isoWeekNumbering = iso;
                    }
                }
            }
        }

        var backingTypeName = kind switch
        {
            "DateTime" => "System.DateTime",
            "DateTimeOffset" => "System.DateTimeOffset",
            "TimeOnly" => "System.TimeOnly",
            _ => "System.DateOnly"
        };

        var containingList = EricksonLopez.DomainPrimitives.Internal.GeneratorSharedCatalog.ExtractContainingTypeDeclarations(typeSymbol);

        var defaults = GeneratorHelpers.ExtractAssemblyDefaults(semanticModel.Compilation);

        return new DatePrimitiveTypeInfo(
            Namespace: typeSymbol.ContainingNamespace.IsGlobalNamespace ? string.Empty : typeSymbol.ContainingNamespace.ToDisplayString(),
            TypeName: typeSymbol.Name,
            BackingTypeName: backingTypeName,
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
            Kind: kind,
            PastOnly: pastOnly,
            FutureOnly: futureOnly,
            MaxAge: maxAge,
            DomainShortcut: domainShortcut,
            CustomExceptionType: defaults.ExceptionTypeFullName,
            MinYear: minYear,
            AllowWeekends: allowWeekends,
            CustomValidators: new EquatableArray<string>(customValidators.ToImmutable()),
            IsoWeekNumbering: isoWeekNumbering);
    }

    private static string QualifyDateBackingType(string backingTypeName) => backingTypeName switch
    {
        "DateTime" or "System.DateTime" => "global::System.DateTime",
        "DateTimeOffset" or "System.DateTimeOffset" => "global::System.DateTimeOffset",
        "TimeOnly" or "System.TimeOnly" => "global::System.TimeOnly",
        "DateOnly" or "System.DateOnly" => "global::System.DateOnly",
        _ => backingTypeName.StartsWith("global::", StringComparison.Ordinal) ? backingTypeName : $"global::{backingTypeName}"
    };

    internal static string GenerateDatePrimitive(DatePrimitiveTypeInfo info)
    {
        var backingType = QualifyDateBackingType(info.BackingTypeName);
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


        sb.AppendLine("[global::System.CodeDom.Compiler.GeneratedCode(\"EricksonLopez.DomainPrimitives.Generators\", \"4.0.0\")]");
        sb.AppendLine($"[global::System.Text.Json.Serialization.JsonConverter(typeof({info.TypeName}JsonConverter))]");
        sb.AppendLine($"[global::System.ComponentModel.TypeConverter(typeof({info.TypeName}TypeConverter))]");
        sb.AppendLine($"[global::System.Diagnostics.DebuggerDisplay(\"{{{info.TypeName}}}({{IsDefault ? \\\"<default>\\\" : _value}})\")]");
        sb.AppendLine("[global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]");
        sb.AppendLine("[global::System.Diagnostics.DebuggerStepThrough]");
        sb.AppendLine($"{info.Accessibility} readonly partial record struct {info.TypeName} :");
        sb.IncreaseIndent();
        sb.AppendLine($"global::EricksonLopez.DomainPrimitives.IDomainPrimitive<{info.TypeName}, {backingType}>,");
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
        sb.AppendLine($"global::System.Numerics.IEqualityOperators<{info.TypeName}, {info.TypeName}, bool>,");
        sb.AppendLine($"global::System.Numerics.IComparisonOperators<{info.TypeName}, {info.TypeName}, bool>");
        sb.DecreaseIndent();
        sb.OpenBrace();

        // Backing field
        sb.AppendLine($"private readonly {backingType} _value;");
        sb.AppendLine("private readonly bool _isInitialized;");
        sb.AppendLine();
        sb.AppendLine("/// <summary>Gets a value indicating whether this instance was created via <see langword=\"default\"/> rather than a factory method.</summary>");
        sb.AppendLine("public bool IsDefault => !_isInitialized;");
        sb.AppendLine();
        sb.AppendLine($"/// <summary>Gets the underlying validated <c>{backingType.Replace("global::", "")}</c> value.</summary>");
        sb.AppendLine("/// <exception cref=\"global::System.InvalidOperationException\">The instance is the uninitialized <see langword=\"default\"/> value.</exception>");
        sb.AppendLine($"public {backingType} Value");
        sb.OpenBrace();
        sb.AppendLine("[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]");
        sb.AppendLine("get");
        sb.OpenBrace();
        sb.AppendLine($"if (IsDefault) throw new global::System.InvalidOperationException($\"Value accessed on a default instance of {info.TypeName}. Check IsDefault before accessing Value.\");");
        sb.AppendLine("return _value;");
        sb.CloseBrace();
        sb.CloseBrace();
        sb.AppendLine();

        sb.AppendLine("/// <inheritdoc/>");
        sb.AppendLine($"public static string PrimitiveName => \"{info.TypeName}\";");
        sb.AppendLine();

        sb.AppendLine($"/// <summary>Defines canonical validation error codes for <see cref=\"{info.TypeName}\"/>.</summary>");
        sb.AppendLine("public static class Errors");
        sb.OpenBrace();
        sb.AppendLine("/// <summary>Error code emitted when a required input value is <see langword=\"null\"/>.</summary>");
        sb.AppendLine("public const string NullInput = \"NULL_INPUT\";");
        sb.AppendLine("/// <summary>Error code emitted when the temporal value violates past, future, age, or minimum-year constraints.</summary>");
        sb.AppendLine("public const string Temporal = \"TEMPORAL\";");
        sb.AppendLine("/// <summary>Error code emitted when a custom domain invariant fails.</summary>");
        sb.AppendLine("public const string Invariant = \"INVARIANT\";");
        sb.AppendLine("/// <summary>Error code emitted when a business date falls on a disallowed weekend.</summary>");
        sb.AppendLine("public const string BusinessDate = \"BUSINESS_DATE\";");
        sb.CloseBrace();
        sb.AppendLine();

        sb.AppendLine($"private {info.TypeName}({backingType} value)");
        sb.OpenBrace();
        sb.AppendLine("_value = value;");
        sb.AppendLine("_isInitialized = true;");
        sb.CloseBrace();
        sb.AppendLine();

        GenerateValidation(sb, info);
        GenerateFactoryMethods(sb, info);
        GenerateParsing(sb, info);
        GenerateFormatting(sb, info);
        GenerateOperators(sb, info);
        GenerateComparison(sb, info);
        GenerateTypeConverter(sb, info);
        GenerateShortcutMethods(sb, info);
        GeneratorHelpers.GenerateJsonConverter(sb, info.TypeName, backingType, rejectsNull: true);
        sb.CloseBrace();

        foreach (var _ in info.ContainingTypes.Values)
        {
            sb.CloseBrace();
        }

        return sb.ToString();
    }

    private static void GenerateValidation(SourceBuilder sb, DatePrimitiveTypeInfo info)
    {
        var backingType = QualifyDateBackingType(info.BackingTypeName);
        sb.AppendLine("// ─── Validation ─────────────────────────────────────────────────");
        sb.AppendLine();

        var valExType = !string.IsNullOrEmpty(info.CustomExceptionType)
            ? (info.CustomExceptionType!.StartsWith("global::", StringComparison.Ordinal) ? info.CustomExceptionType : $"global::{info.CustomExceptionType}")
            : "global::EricksonLopez.DomainPrimitives.DomainPrimitiveValidationException";
        sb.AppendLine("#if NET8_0_OR_GREATER");
        sb.AppendLine($"/// <summary>Validates <paramref name=\"value\"/> against the temporal and structural rules of <see cref=\"{info.TypeName}\"/> using <see cref=\"global::System.TimeProvider.System\"/>.</summary>");
        sb.AppendLine("/// <param name=\"value\">The temporal value to validate.</param>");
        sb.AppendLine($"/// <exception cref=\"{valExType}\"><paramref name=\"value\"/> fails domain validation rules.</exception>");
        sb.AppendLine("[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]");
        sb.AppendLine($"public static void Validate({backingType} value) => Validate(value, null);");
        sb.AppendLine();
        sb.AppendLine($"/// <summary>Validates <paramref name=\"value\"/> against the temporal and structural rules of <see cref=\"{info.TypeName}\"/> using <paramref name=\"timeProvider\"/>.</summary>");
        sb.AppendLine("/// <param name=\"value\">The temporal value to validate.</param>");
        sb.AppendLine("/// <param name=\"timeProvider\">The <see cref=\"global::System.TimeProvider\"/> used to obtain the current UTC time, or <see langword=\"null\"/> to use <see cref=\"global::System.TimeProvider.System\"/>.</param>");
        sb.AppendLine($"/// <exception cref=\"{valExType}\"><paramref name=\"value\"/> fails domain validation rules.</exception>");
        sb.AppendLine("[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]");
        sb.AppendLine($"public static void Validate({backingType} value, global::System.TimeProvider? timeProvider)");
        sb.OpenBrace();
        sb.AppendLine("var error = TryValidate(value, timeProvider);");
        if (!string.IsNullOrEmpty(info.CustomExceptionType))
            sb.AppendLine($"if (error.IsError) throw new {info.CustomExceptionType}(error.Message);");
        else
            sb.AppendLine("if (error.IsError) throw new global::EricksonLopez.DomainPrimitives.DomainPrimitiveValidationException(error);");
        sb.CloseBrace();
        sb.AppendLine();

        sb.AppendLine("[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]");
        sb.AppendLine($"private static global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError TryValidate({backingType} value, global::System.TimeProvider? timeProvider = null)");
        sb.OpenBrace();

        if (info.PastOnly || info.FutureOnly || info.MaxAge.HasValue)
        {
            sb.AppendLine("timeProvider ??= global::System.TimeProvider.System;");
            string nowExpr = info.Kind switch
            {
                "DateOnly" => "global::System.DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime)",
                "TimeOnly" => "global::System.TimeOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime)",
                "DateTimeOffset" => "timeProvider.GetUtcNow()",
                _ => "timeProvider.GetUtcNow().UtcDateTime"
            };

            sb.AppendLine($"var now = {nowExpr};");

            if (info.PastOnly)
            {
                sb.AppendLine($"if (value >= now)");
                sb.IncreaseIndent();
                sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"TEMPORAL\", \"{info.TypeName} must be in the past.\");");
                sb.DecreaseIndent();
            }

            if (info.FutureOnly)
            {
                sb.AppendLine($"if (value <= now)");
                sb.IncreaseIndent();
                sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"TEMPORAL\", \"{info.TypeName} must be in the future.\");");
                sb.DecreaseIndent();
            }

            if (info.DomainShortcut == "BirthDate" && info.MaxAge.HasValue)
            {
                sb.AppendLine($"var age = now.Year - value.Year;");
                sb.AppendLine($"if (value > now.AddYears(-age)) age--;");
                sb.AppendLine($"if (age > {info.MaxAge.Value})");
                sb.IncreaseIndent();
                sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"TEMPORAL\", $\"{info.TypeName} exceeds maximum age of {info.MaxAge.Value}.\");");
                sb.DecreaseIndent();
            }
        }

        if (info.DomainShortcut == "FiscalYear" && info.MinYear.HasValue)
        {
            sb.AppendLine($"if (value.Year < {info.MinYear.Value})");
            sb.IncreaseIndent();
            sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"TEMPORAL\", $\"{info.TypeName} year must be >= {info.MinYear.Value}.\");");
            sb.DecreaseIndent();
        }

        if (info.DomainShortcut == "BusinessDate" && !info.AllowWeekends)
        {
            sb.AppendLine("if (value.DayOfWeek is global::System.DayOfWeek.Saturday or global::System.DayOfWeek.Sunday)");
            sb.IncreaseIndent();
            sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"BUSINESS_DATE\", $\"{info.TypeName} cannot fall on a weekend (Saturday or Sunday).\");");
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
        sb.AppendLine("#else");
        sb.AppendLine($"/// <summary>Validates <paramref name=\"value\"/> against the temporal and structural rules of <see cref=\"{info.TypeName}\"/>.</summary>");
        sb.AppendLine("/// <param name=\"value\">The temporal value to validate.</param>");
        sb.AppendLine($"/// <exception cref=\"{valExType}\"><paramref name=\"value\"/> fails domain validation rules.</exception>");
        sb.AppendLine("[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]");
        sb.AppendLine($"public static void Validate({backingType} value)");
        sb.OpenBrace();
        sb.AppendLine("var error = TryValidate(value);");
        if (!string.IsNullOrEmpty(info.CustomExceptionType))
            sb.AppendLine($"if (error.IsError) throw new {info.CustomExceptionType}(error.Message);");
        else
            sb.AppendLine("if (error.IsError) throw new global::EricksonLopez.DomainPrimitives.DomainPrimitiveValidationException(error);");
        sb.CloseBrace();
        sb.AppendLine();

        sb.AppendLine("[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]");
        sb.AppendLine($"private static global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError TryValidate({backingType} value)");
        sb.OpenBrace();

        if (info.PastOnly || info.FutureOnly || info.MaxAge.HasValue)
        {
            string nowExpr = info.Kind switch
            {
                "DateOnly" => "global::System.DateOnly.FromDateTime(global::System.DateTime.UtcNow)",
                "TimeOnly" => "global::System.TimeOnly.FromDateTime(global::System.DateTime.UtcNow)",
                "DateTimeOffset" => "global::System.DateTimeOffset.UtcNow",
                _ => "global::System.DateTime.UtcNow"
            };

            sb.AppendLine($"var now = {nowExpr};");

            if (info.PastOnly)
            {
                sb.AppendLine($"if (value >= now)");
                sb.IncreaseIndent();
                sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"TEMPORAL\", \"{info.TypeName} must be in the past.\");");
                sb.DecreaseIndent();
            }

            if (info.FutureOnly)
            {
                sb.AppendLine($"if (value <= now)");
                sb.IncreaseIndent();
                sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"TEMPORAL\", \"{info.TypeName} must be in the future.\");");
                sb.DecreaseIndent();
            }

            if (info.DomainShortcut == "BirthDate" && info.MaxAge.HasValue)
            {
                sb.AppendLine($"var age = now.Year - value.Year;");
                sb.AppendLine($"if (value > now.AddYears(-age)) age--;");
                sb.AppendLine($"if (age > {info.MaxAge.Value})");
                sb.IncreaseIndent();
                sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"TEMPORAL\", $\"{info.TypeName} exceeds maximum age of {info.MaxAge.Value}.\");");
                sb.DecreaseIndent();
            }
        }

        if (info.DomainShortcut == "FiscalYear" && info.MinYear.HasValue)
        {
            sb.AppendLine($"if (value.Year < {info.MinYear.Value})");
            sb.IncreaseIndent();
            sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"TEMPORAL\", $\"{info.TypeName} year must be >= {info.MinYear.Value}.\");");
            sb.DecreaseIndent();
        }

        if (info.DomainShortcut == "BusinessDate" && !info.AllowWeekends)
        {
            sb.AppendLine("if (value.DayOfWeek is global::System.DayOfWeek.Saturday or global::System.DayOfWeek.Sunday)");
            sb.IncreaseIndent();
            sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"BUSINESS_DATE\", $\"{info.TypeName} cannot fall on a weekend (Saturday or Sunday).\");");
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
        sb.AppendLine("#endif");
        sb.AppendLine();

        sb.AppendLine("[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]");
        sb.AppendLine($"private static global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError TryValidateStructural({backingType} value)");
        sb.OpenBrace();
        if (info.DomainShortcut == "FiscalYear" && info.MinYear.HasValue)
        {
            sb.AppendLine($"if (value.Year < {info.MinYear.Value})");
            sb.IncreaseIndent();
            sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"TEMPORAL\", $\"{info.TypeName} year must be >= {info.MinYear.Value}.\");");
            sb.DecreaseIndent();
        }
        if (info.DomainShortcut == "BusinessDate" && !info.AllowWeekends)
        {
            sb.AppendLine("if (value.DayOfWeek is global::System.DayOfWeek.Saturday or global::System.DayOfWeek.Sunday)");
            sb.IncreaseIndent();
            sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"BUSINESS_DATE\", $\"{info.TypeName} cannot fall on a weekend (Saturday or Sunday).\");");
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

    private static void EmitTemporalNormalization(SourceBuilder sb, DatePrimitiveTypeInfo info)
    {
        if (info.Kind == "DateTime" || info.BackingTypeName is "DateTime" or "System.DateTime" or "global::System.DateTime")
        {
            sb.AppendLine("value = value.Kind switch");
            sb.OpenBrace();
            sb.AppendLine("global::System.DateTimeKind.Unspecified => global::System.DateTime.SpecifyKind(value, global::System.DateTimeKind.Utc),");
            sb.AppendLine("global::System.DateTimeKind.Local => value.ToUniversalTime(),");
            sb.AppendLine("_ => value");
            sb.CloseBrace();
            sb.AppendLine(";");
        }
        else if (info.DomainShortcut == "Month")
        {
            sb.AppendLine("value = new global::System.DateOnly(value.Year, value.Month, 1);");
        }
        else if (info.DomainShortcut == "Quarter")
        {
            sb.AppendLine("value = new global::System.DateOnly(value.Year, ((value.Month - 1) / 3) * 3 + 1, 1);");
        }
        else if (info.DomainShortcut == "Week" && info.IsoWeekNumbering)
        {
            sb.AppendLine("int __isoDelta = ((int)value.DayOfWeek + 6) % 7;");
            sb.AppendLine("if (value.DayNumber >= __isoDelta) value = value.AddDays(-__isoDelta);");
        }
    }

    private static void GenerateFactoryMethods(SourceBuilder sb, DatePrimitiveTypeInfo info)
    {
        sb.AppendLine("// ─── Factory Methods ─────────────────────────────────────────────");
        sb.AppendLine();

        var dateExType = !string.IsNullOrEmpty(info.CustomExceptionType)
            ? (info.CustomExceptionType!.StartsWith("global::", StringComparison.Ordinal) ? info.CustomExceptionType : $"global::{info.CustomExceptionType}")
            : "global::EricksonLopez.DomainPrimitives.DomainPrimitiveValidationException";
        sb.AppendLine($"/// <summary>Reconstitutes a persisted <see cref=\"{info.TypeName}\"/> while enforcing structural invariants without wall-clock rejection.</summary>");
        sb.AppendLine("/// <param name=\"value\">The persisted temporal value to normalize and structurally validate.</param>");
        sb.AppendLine($"/// <returns>A reconstituted <see cref=\"{info.TypeName}\"/> instance.</returns>");
        sb.AppendLine($"/// <exception cref=\"{dateExType}\"><paramref name=\"value\"/> violates structural domain invariants.</exception>");
        var backingType = QualifyDateBackingType(info.BackingTypeName);
        sb.AppendLine("[global::System.ComponentModel.EditorBrowsable(global::System.ComponentModel.EditorBrowsableState.Never)]");
        sb.AppendLine("[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]");
        sb.AppendLine($"public static {info.TypeName} Reconstitute({backingType} value)");
        sb.OpenBrace();
        EmitTemporalNormalization(sb, info);
        sb.AppendLine("var error = TryValidateStructural(value);");
        if (!string.IsNullOrEmpty(info.CustomExceptionType))
            sb.AppendLine($"if (error.IsError) throw new {info.CustomExceptionType}(error.Message);");
        else
            sb.AppendLine("if (error.IsError) throw new global::EricksonLopez.DomainPrimitives.DomainPrimitiveValidationException(error);");
        sb.AppendLine($"return new {info.TypeName}(value);");
        sb.CloseBrace();
        sb.AppendLine();

        sb.AppendLine("#if NET8_0_OR_GREATER");
        sb.AppendLine($"/// <summary>Creates a validated <see cref=\"{info.TypeName}\"/> instance from <paramref name=\"value\"/> using <see cref=\"global::System.TimeProvider.System\"/>.</summary>");
        sb.AppendLine("/// <param name=\"value\">The temporal value to normalize and validate.</param>");
        sb.AppendLine($"/// <returns>A validated <see cref=\"{info.TypeName}\"/> instance.</returns>");
        sb.AppendLine($"/// <exception cref=\"{dateExType}\"><paramref name=\"value\"/> fails domain validation rules.</exception>");
        sb.AppendLine("[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]");
        sb.AppendLine($"public static {info.TypeName} Create({backingType} value) => Create(value, null);");
        sb.AppendLine();
        sb.AppendLine($"/// <summary>Creates a validated <see cref=\"{info.TypeName}\"/> instance from <paramref name=\"value\"/> using <paramref name=\"timeProvider\"/>.</summary>");
        sb.AppendLine("/// <param name=\"value\">The temporal value to normalize and validate.</param>");
        sb.AppendLine("/// <param name=\"timeProvider\">The <see cref=\"global::System.TimeProvider\"/> used to obtain the current UTC time, or <see langword=\"null\"/> to use <see cref=\"global::System.TimeProvider.System\"/>.</param>");
        sb.AppendLine($"/// <returns>A validated <see cref=\"{info.TypeName}\"/> instance.</returns>");
        sb.AppendLine($"/// <exception cref=\"{dateExType}\"><paramref name=\"value\"/> fails domain validation rules.</exception>");
        sb.AppendLine("[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]");
        sb.AppendLine($"public static {info.TypeName} Create({backingType} value, global::System.TimeProvider? timeProvider)");
        sb.OpenBrace();
        EmitTemporalNormalization(sb, info);
        sb.AppendLine("Validate(value, timeProvider);");
        sb.AppendLine($"return new {info.TypeName}(value);");
        sb.CloseBrace();
        sb.AppendLine();

        sb.AppendLine($"/// <summary>Attempts to create a validated <see cref=\"{info.TypeName}\"/> instance without throwing on validation failure.</summary>");
        sb.AppendLine("/// <param name=\"value\">The temporal value to normalize and validate.</param>");
        sb.AppendLine($"/// <param name=\"result\">When this method returns <see langword=\"true\"/>, contains the created <see cref=\"{info.TypeName}\"/>; otherwise, <see langword=\"default\"/>.</param>");
        sb.AppendLine("/// <param name=\"validationError\">When this method returns <see langword=\"false\"/>, contains the structured validation error; otherwise, <see cref=\"global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError.None\"/>.</param>");
        sb.AppendLine("/// <returns><see langword=\"true\"/> if <paramref name=\"value\"/> passed validation; otherwise, <see langword=\"false\"/>.</returns>");
        sb.AppendLine("[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]");
        sb.AppendLine($"public static bool TryCreate({backingType} value, out {info.TypeName} result, out global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError validationError) => TryCreate(value, null, out result, out validationError);");
        sb.AppendLine();

        sb.AppendLine($"/// <summary>Attempts to create a validated <see cref=\"{info.TypeName}\"/> instance using <paramref name=\"timeProvider\"/> without throwing on validation failure.</summary>");
        sb.AppendLine("/// <param name=\"value\">The temporal value to normalize and validate.</param>");
        sb.AppendLine("/// <param name=\"timeProvider\">The <see cref=\"global::System.TimeProvider\"/> used to obtain the current UTC time, or <see langword=\"null\"/> to use <see cref=\"global::System.TimeProvider.System\"/>.</param>");
        sb.AppendLine($"/// <param name=\"result\">When this method returns <see langword=\"true\"/>, contains the created <see cref=\"{info.TypeName}\"/>; otherwise, <see langword=\"default\"/>.</param>");
        sb.AppendLine("/// <param name=\"validationError\">When this method returns <see langword=\"false\"/>, contains the structured validation error; otherwise, <see cref=\"global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError.None\"/>.</param>");
        sb.AppendLine("/// <returns><see langword=\"true\"/> if <paramref name=\"value\"/> passed validation; otherwise, <see langword=\"false\"/>.</returns>");
        sb.AppendLine("[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]");
        sb.AppendLine($"public static bool TryCreate({backingType} value, global::System.TimeProvider? timeProvider, out {info.TypeName} result, out global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError validationError)");
        sb.OpenBrace();
        EmitTemporalNormalization(sb, info);
        sb.AppendLine("validationError = TryValidate(value, timeProvider);");
        sb.AppendLine("if (validationError.IsError)");
        sb.OpenBrace();
        sb.AppendLine("result = default;");
        sb.AppendLine("return false;");
        sb.CloseBrace();
        sb.AppendLine($"result = new {info.TypeName}(value);");
        sb.AppendLine("return true;");
        sb.CloseBrace();
        sb.AppendLine();
        sb.AppendLine("#else");
        sb.AppendLine($"/// <summary>Creates a validated <see cref=\"{info.TypeName}\"/> instance from <paramref name=\"value\"/>.</summary>");
        sb.AppendLine("/// <param name=\"value\">The temporal value to normalize and validate.</param>");
        sb.AppendLine($"/// <returns>A validated <see cref=\"{info.TypeName}\"/> instance.</returns>");
        sb.AppendLine($"/// <exception cref=\"{dateExType}\"><paramref name=\"value\"/> fails domain validation rules.</exception>");
        sb.AppendLine("[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]");
        sb.AppendLine($"public static {info.TypeName} Create({backingType} value)");
        sb.OpenBrace();
        EmitTemporalNormalization(sb, info);
        sb.AppendLine("Validate(value);");
        sb.AppendLine($"return new {info.TypeName}(value);");
        sb.CloseBrace();
        sb.AppendLine();

        sb.AppendLine($"/// <summary>Attempts to create a validated <see cref=\"{info.TypeName}\"/> instance without throwing on validation failure.</summary>");
        sb.AppendLine("/// <param name=\"value\">The temporal value to normalize and validate.</param>");
        sb.AppendLine($"/// <param name=\"result\">When this method returns <see langword=\"true\"/>, contains the created <see cref=\"{info.TypeName}\"/>; otherwise, <see langword=\"default\"/>.</param>");
        sb.AppendLine("/// <param name=\"validationError\">When this method returns <see langword=\"false\"/>, contains the structured validation error; otherwise, <see cref=\"global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError.None\"/>.</param>");
        sb.AppendLine("/// <returns><see langword=\"true\"/> if <paramref name=\"value\"/> passed validation; otherwise, <see langword=\"false\"/>.</returns>");
        sb.AppendLine("[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]");
        sb.AppendLine($"public static bool TryCreate({backingType} value, out {info.TypeName} result, out global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError validationError)");
        sb.OpenBrace();
        EmitTemporalNormalization(sb, info);
        sb.AppendLine("validationError = TryValidate(value);");
        sb.AppendLine("if (validationError.IsError)");
        sb.OpenBrace();
        sb.AppendLine("result = default;");
        sb.AppendLine("return false;");
        sb.CloseBrace();
        sb.AppendLine($"result = new {info.TypeName}(value);");
        sb.AppendLine("return true;");
        sb.CloseBrace();
        sb.AppendLine();
        sb.AppendLine("#endif");
    }

    private static void GenerateParsing(SourceBuilder sb, DatePrimitiveTypeInfo info)
    {
        sb.AppendLine("// ─── Parsing ─────────────────────────────────────────────────────");
        sb.AppendLine();

        sb.AppendLine($"/// <summary>Parses a string representation into a validated <see cref=\"{info.TypeName}\"/> using default formatting rules.</summary>");
        sb.AppendLine("/// <param name=\"s\">The string representation of the temporal value.</param>");
        sb.AppendLine($"/// <returns>A validated <see cref=\"{info.TypeName}\"/> parsed from <paramref name=\"s\"/>.</returns>");
        sb.AppendLine("/// <exception cref=\"global::System.FormatException\"><paramref name=\"s\"/> is not a valid representation or fails domain validation.</exception>");
        sb.AppendLine($"public static {info.TypeName} Parse(string s) => Parse(s, null);");
        sb.AppendLine($"/// <summary>Parses a string representation into a validated <see cref=\"{info.TypeName}\"/> using <paramref name=\"provider\"/>.</summary>");
        sb.AppendLine("/// <param name=\"s\">The string representation of the temporal value.</param>");
        sb.AppendLine("/// <param name=\"provider\">An object that supplies culture-specific formatting information, or <see langword=\"null\"/>.</param>");
        sb.AppendLine($"/// <returns>A validated <see cref=\"{info.TypeName}\"/> parsed from <paramref name=\"s\"/>.</returns>");
        sb.AppendLine("/// <exception cref=\"global::System.FormatException\"><paramref name=\"s\"/> is not a valid representation or fails domain validation.</exception>");
        sb.AppendLine($"public static {info.TypeName} Parse(string s, global::System.IFormatProvider? provider)");
        sb.OpenBrace();
        sb.AppendLine("if (TryParse(s, provider, out var result)) return result;");
        sb.AppendLine($"throw new global::System.FormatException(\"The input value is not valid for {info.TypeName}.\");");
        sb.CloseBrace();
        sb.AppendLine();

        var backingType = QualifyDateBackingType(info.BackingTypeName);
        var parseCallStr = info.Kind == "DateTime"
            ? $"{backingType}.TryParse(s, provider, global::System.Globalization.DateTimeStyles.AdjustToUniversal | global::System.Globalization.DateTimeStyles.AssumeUniversal, out var parsed)"
            : $"{backingType}.TryParse(s, provider, out var parsed)";
        var parseCallSpan = info.Kind == "DateTime"
            ? $"{backingType}.TryParse(s, provider, global::System.Globalization.DateTimeStyles.AdjustToUniversal | global::System.Globalization.DateTimeStyles.AssumeUniversal, out var parsed)"
            : $"{backingType}.TryParse(s, provider, out var parsed)";

        sb.AppendLine($"/// <summary>Attempts to parse a string representation into a validated <see cref=\"{info.TypeName}\"/>.</summary>");
        sb.AppendLine("/// <param name=\"s\">The string representation to parse, or <see langword=\"null\"/>.</param>");
        sb.AppendLine("/// <param name=\"provider\">An object that supplies culture-specific formatting information, or <see langword=\"null\"/>.</param>");
        sb.AppendLine($"/// <param name=\"result\">When this method returns <see langword=\"true\"/>, contains the parsed <see cref=\"{info.TypeName}\"/>; otherwise, <see langword=\"default\"/>.</param>");
        sb.AppendLine("/// <returns><see langword=\"true\"/> if <paramref name=\"s\"/> was parsed and validated successfully; otherwise, <see langword=\"false\"/>.</returns>");
        sb.AppendLine($"public static bool TryParse([global::System.Diagnostics.CodeAnalysis.NotNullWhen(true)] string? s, global::System.IFormatProvider? provider, out {info.TypeName} result)");
        sb.OpenBrace();
        sb.AppendLine("if (s is not null && s.Length <= 128 && " + parseCallStr + ")");
        sb.OpenBrace();
        sb.AppendLine($"if (TryCreate(parsed, out result, out _)) return true;");
        sb.CloseBrace();
        sb.AppendLine("result = default;");
        sb.AppendLine("return false;");
        sb.CloseBrace();
        sb.AppendLine();

        sb.AppendLine("#if NET8_0_OR_GREATER");
        sb.AppendLine($"/// <summary>Parses a string representation into a validated <see cref=\"{info.TypeName}\"/> using the specified format provider and time provider.</summary>");
        sb.AppendLine("/// <param name=\"s\">The string representation of the temporal value.</param>");
        sb.AppendLine("/// <param name=\"provider\">An object that supplies culture-specific formatting information, or <see langword=\"null\"/>.</param>");
        sb.AppendLine("/// <param name=\"timeProvider\">The <see cref=\"global::System.TimeProvider\"/> used during temporal validation, or <see langword=\"null\"/>.</param>");
        sb.AppendLine($"/// <returns>A validated <see cref=\"{info.TypeName}\"/> parsed from <paramref name=\"s\"/>.</returns>");
        sb.AppendLine("/// <exception cref=\"global::System.FormatException\"><paramref name=\"s\"/> is not a valid representation or fails domain validation.</exception>");
        sb.AppendLine("[global::System.ComponentModel.EditorBrowsable(global::System.ComponentModel.EditorBrowsableState.Never)]");
        sb.AppendLine($"public static {info.TypeName} Parse(string s, global::System.IFormatProvider? provider, global::System.TimeProvider? timeProvider)");
        sb.OpenBrace();
        sb.AppendLine("if (TryParse(s, provider, timeProvider, out var result)) return result;");
        sb.AppendLine($"throw new global::System.FormatException(\"The input value is not valid for {info.TypeName}.\");");
        sb.CloseBrace();
        sb.AppendLine();
        sb.AppendLine($"/// <summary>Attempts to parse a string representation into a validated <see cref=\"{info.TypeName}\"/> using <paramref name=\"timeProvider\"/>.</summary>");
        sb.AppendLine("/// <param name=\"s\">The string representation to parse, or <see langword=\"null\"/>.</param>");
        sb.AppendLine("/// <param name=\"provider\">An object that supplies culture-specific formatting information, or <see langword=\"null\"/>.</param>");
        sb.AppendLine("/// <param name=\"timeProvider\">The <see cref=\"global::System.TimeProvider\"/> used during temporal validation, or <see langword=\"null\"/>.</param>");
        sb.AppendLine($"/// <param name=\"result\">When this method returns <see langword=\"true\"/>, contains the parsed <see cref=\"{info.TypeName}\"/>; otherwise, <see langword=\"default\"/>.</param>");
        sb.AppendLine("/// <returns><see langword=\"true\"/> if <paramref name=\"s\"/> was parsed and validated successfully; otherwise, <see langword=\"false\"/>.</returns>");
        sb.AppendLine("[global::System.ComponentModel.EditorBrowsable(global::System.ComponentModel.EditorBrowsableState.Never)]");
        sb.AppendLine($"public static bool TryParse([global::System.Diagnostics.CodeAnalysis.NotNullWhen(true)] string? s, global::System.IFormatProvider? provider, global::System.TimeProvider? timeProvider, out {info.TypeName} result)");
        sb.OpenBrace();
        sb.AppendLine("if (s is not null && s.Length <= 128 && " + parseCallStr + ")");
        sb.OpenBrace();
        sb.AppendLine("if (TryCreate(parsed, timeProvider, out result, out _)) return true;");
        sb.CloseBrace();
        sb.AppendLine("result = default;");
        sb.AppendLine("return false;");
        sb.CloseBrace();
        sb.AppendLine("#endif");
        sb.AppendLine();

        sb.AppendLine($"/// <summary>Parses a character span into a validated <see cref=\"{info.TypeName}\"/>.</summary>");
        sb.AppendLine("/// <param name=\"s\">The character span containing the temporal value.</param>");
        sb.AppendLine("/// <param name=\"provider\">An object that supplies culture-specific formatting information, or <see langword=\"null\"/>.</param>");
        sb.AppendLine($"/// <returns>A validated <see cref=\"{info.TypeName}\"/> parsed from <paramref name=\"s\"/>.</returns>");
        sb.AppendLine("/// <exception cref=\"global::System.FormatException\"><paramref name=\"s\"/> is not a valid representation or fails domain validation.</exception>");
        sb.AppendLine($"public static {info.TypeName} Parse(global::System.ReadOnlySpan<char> s, global::System.IFormatProvider? provider = null)");
        sb.OpenBrace();
        sb.AppendLine($"if (TryParse(s, provider, out var result)) return result;");
        sb.AppendLine($"throw new global::System.FormatException(\"The span value is not valid.\");");
        sb.CloseBrace();
        sb.AppendLine();

        sb.AppendLine($"/// <summary>Attempts to parse a character span into a validated <see cref=\"{info.TypeName}\"/>.</summary>");
        sb.AppendLine("/// <param name=\"s\">The character span containing the temporal value.</param>");
        sb.AppendLine("/// <param name=\"provider\">An object that supplies culture-specific formatting information, or <see langword=\"null\"/>.</param>");
        sb.AppendLine($"/// <param name=\"result\">When this method returns <see langword=\"true\"/>, contains the parsed <see cref=\"{info.TypeName}\"/>; otherwise, <see langword=\"default\"/>.</param>");
        sb.AppendLine("/// <returns><see langword=\"true\"/> if <paramref name=\"s\"/> was parsed and validated successfully; otherwise, <see langword=\"false\"/>.</returns>");
        sb.AppendLine($"public static bool TryParse(global::System.ReadOnlySpan<char> s, global::System.IFormatProvider? provider, out {info.TypeName} result)");
        sb.OpenBrace();
        sb.AppendLine("if (s.Length <= 128 && " + parseCallSpan + ")");
        sb.OpenBrace();
        sb.AppendLine($"if (TryCreate(parsed, out result, out _)) return true;");
        sb.CloseBrace();
        sb.AppendLine("result = default;");
        sb.AppendLine("return false;");
        sb.CloseBrace();
        sb.AppendLine();

        sb.AppendLine("#if NET8_0_OR_GREATER");
        sb.AppendLine($"/// <summary>Parses a UTF-8 byte span into a validated <see cref=\"{info.TypeName}\"/>.</summary>");
        sb.AppendLine("/// <param name=\"utf8Text\">The UTF-8 encoded character span containing the temporal value.</param>");
        sb.AppendLine("/// <param name=\"provider\">An object that supplies culture-specific formatting information, or <see langword=\"null\"/>.</param>");
        sb.AppendLine($"/// <returns>A validated <see cref=\"{info.TypeName}\"/> parsed from <paramref name=\"utf8Text\"/>.</returns>");
        sb.AppendLine("/// <exception cref=\"global::System.FormatException\"><paramref name=\"utf8Text\"/> is not valid UTF-8 or fails domain validation.</exception>");
        sb.AppendLine($"public static {info.TypeName} Parse(global::System.ReadOnlySpan<byte> utf8Text, global::System.IFormatProvider? provider = null)");
        sb.OpenBrace();
        sb.AppendLine($"if (TryParse(utf8Text, provider, out var result)) return result;");
        sb.AppendLine($"throw new global::System.FormatException(\"The UTF-8 span value is not valid.\");");
        sb.CloseBrace();
        sb.AppendLine();

        sb.AppendLine($"/// <summary>Attempts to parse a UTF-8 byte span into a validated <see cref=\"{info.TypeName}\"/>.</summary>");
        sb.AppendLine("/// <param name=\"utf8Text\">The UTF-8 encoded character span containing the temporal value.</param>");
        sb.AppendLine("/// <param name=\"provider\">An object that supplies culture-specific formatting information, or <see langword=\"null\"/>.</param>");
        sb.AppendLine($"/// <param name=\"result\">When this method returns <see langword=\"true\"/>, contains the parsed <see cref=\"{info.TypeName}\"/>; otherwise, <see langword=\"default\"/>.</param>");
        sb.AppendLine("/// <returns><see langword=\"true\"/> if <paramref name=\"utf8Text\"/> was parsed and validated successfully; otherwise, <see langword=\"false\"/>.</returns>");
        sb.AppendLine($"public static bool TryParse(global::System.ReadOnlySpan<byte> utf8Text, global::System.IFormatProvider? provider, out {info.TypeName} result)");
        sb.OpenBrace();
        sb.AppendLine("if (utf8Text.Length > 128)");
        sb.OpenBrace();
        sb.AppendLine("result = default;");
        sb.AppendLine("return false;");
        sb.CloseBrace();
        sb.AppendLine("global::System.Span<char> chars = stackalloc char[128];");
        sb.AppendLine("if (global::System.Text.Unicode.Utf8.ToUtf16(utf8Text, chars, out _, out int written, replaceInvalidSequences: false) != global::System.Buffers.OperationStatus.Done)");
        sb.OpenBrace();
        sb.AppendLine("result = default;");
        sb.AppendLine("return false;");
        sb.CloseBrace();
        sb.AppendLine($"if (TryParse((global::System.ReadOnlySpan<char>)chars.Slice(0, written), provider, out result)) return true;");
        sb.AppendLine("result = default;");
        sb.AppendLine("return false;");
        sb.CloseBrace();
        sb.AppendLine("#endif");
        sb.AppendLine();
    }

    private static void GenerateFormatting(SourceBuilder sb, DatePrimitiveTypeInfo info)
    {
        var backingType = QualifyDateBackingType(info.BackingTypeName);
        sb.AppendLine("// ─── Formatting ──────────────────────────────────────────────────");
        sb.AppendLine();

        sb.AppendLine("/// <summary>Deconstructs this instance into its underlying temporal value.</summary>");
        sb.AppendLine("/// <param name=\"value\">When this method returns, receives the underlying validated temporal value.</param>");
        sb.AppendLine("/// <exception cref=\"global::System.InvalidOperationException\">The instance is the uninitialized <see langword=\"default\"/> value.</exception>");
        sb.AppendLine($"public void Deconstruct(out {backingType} value)");
        sb.OpenBrace();
        sb.AppendLine($"if (IsDefault) throw new global::System.InvalidOperationException(\"Cannot deconstruct a default instance of {info.TypeName}.\");");
        sb.AppendLine("value = _value;");
        sb.CloseBrace();
        sb.AppendLine();
        sb.AppendLine("/// <summary>Returns the string representation of the underlying temporal value, or an empty string when <see cref=\"IsDefault\"/> is <see langword=\"true\"/>.</summary>");
        sb.AppendLine("/// <returns>The formatted temporal value, or <see cref=\"string.Empty\"/> for <see langword=\"default\"/> instances.</returns>");
        sb.AppendLine("public override string ToString() => IsDefault ? string.Empty : _value.ToString();");
        sb.AppendLine();

        sb.AppendLine("/// <summary>Formats the underlying temporal value using the specified format string and format provider.</summary>");
        sb.AppendLine("/// <param name=\"format\">A standard or custom date/time format string, or <see langword=\"null\"/>.</param>");
        sb.AppendLine("/// <param name=\"formatProvider\">An object that supplies culture-specific formatting information, or <see langword=\"null\"/>.</param>");
        sb.AppendLine("/// <returns>The formatted temporal value, or <see cref=\"string.Empty\"/> when <see cref=\"IsDefault\"/> is <see langword=\"true\"/>.</returns>");
        sb.AppendLine("public string ToString(string? format, global::System.IFormatProvider? formatProvider)");
        sb.AppendLine("    => IsDefault ? string.Empty : _value.ToString(format, formatProvider);");
        sb.AppendLine();

        sb.AppendLine("/// <summary>Attempts to format the underlying temporal value into the destination character span.</summary>");
        sb.AppendLine("/// <param name=\"destination\">The span in which to write the formatted characters.</param>");
        sb.AppendLine("/// <param name=\"charsWritten\">When this method returns, contains the number of characters written to <paramref name=\"destination\"/>.</param>");
        sb.AppendLine("/// <param name=\"format\">A span containing the characters that represent a standard or custom format string.</param>");
        sb.AppendLine("/// <param name=\"provider\">An optional object that supplies culture-specific formatting information.</param>");
        sb.AppendLine("/// <returns><see langword=\"true\"/> if formatting succeeded (or the instance is <see langword=\"default\"/>); otherwise, <see langword=\"false\"/>.</returns>");
        sb.AppendLine("public bool TryFormat(global::System.Span<char> destination, out int charsWritten, global::System.ReadOnlySpan<char> format = default, global::System.IFormatProvider? provider = null)");
        sb.OpenBrace();
        sb.AppendLine("if (IsDefault) { charsWritten = 0; return true; }");
        sb.AppendLine("return _value.TryFormat(destination, out charsWritten, format, provider);");
        sb.CloseBrace();
        sb.AppendLine();

        sb.AppendLine("#if NET8_0_OR_GREATER");
        sb.AppendLine("/// <summary>Attempts to format the underlying temporal value into the destination UTF-8 byte span.</summary>");
        sb.AppendLine("/// <param name=\"utf8Destination\">The span in which to write the UTF-8 encoded bytes.</param>");
        sb.AppendLine("/// <param name=\"bytesWritten\">When this method returns, contains the number of bytes written to <paramref name=\"utf8Destination\"/>.</param>");
        sb.AppendLine("/// <param name=\"format\">A span containing the characters that represent a standard or custom format string.</param>");
        sb.AppendLine("/// <param name=\"provider\">An optional object that supplies culture-specific formatting information.</param>");
        sb.AppendLine("/// <returns><see langword=\"true\"/> if formatting succeeded (or the instance is <see langword=\"default\"/>); otherwise, <see langword=\"false\"/>.</returns>");
        sb.AppendLine("public bool TryFormat(global::System.Span<byte> utf8Destination, out int bytesWritten, global::System.ReadOnlySpan<char> format = default, global::System.IFormatProvider? provider = null)");
        sb.OpenBrace();
        sb.AppendLine("if (IsDefault) { bytesWritten = 0; return true; }");
        sb.AppendLine("return _value.TryFormat(utf8Destination, out bytesWritten, format, provider);");
        sb.CloseBrace();
        sb.AppendLine("#endif");
        sb.AppendLine();
    }

    private static void GenerateOperators(SourceBuilder sb, DatePrimitiveTypeInfo info)
    {
        var backingType = QualifyDateBackingType(info.BackingTypeName);
        sb.AppendLine("// ─── Operators ────────────────────────────────────────────────────");
        sb.AppendLine();

        var opDateExType = !string.IsNullOrEmpty(info.CustomExceptionType)
            ? (info.CustomExceptionType!.StartsWith("global::", StringComparison.Ordinal) ? info.CustomExceptionType : $"global::{info.CustomExceptionType}")
            : "global::EricksonLopez.DomainPrimitives.DomainPrimitiveValidationException";
        sb.AppendLine($"/// <summary>Explicitly converts a <see cref=\"{info.TypeName}\"/> to its underlying <c>{backingType.Replace("global::", "")}</c> value.</summary>");
        sb.AppendLine($"/// <param name=\"value\">The <see cref=\"{info.TypeName}\"/> instance to convert.</param>");
        sb.AppendLine($"/// <returns>The underlying validated <c>{backingType.Replace("global::", "")}</c> value.</returns>");
        sb.AppendLine("/// <exception cref=\"global::System.InvalidOperationException\"><paramref name=\"value\"/> is the uninitialized <see langword=\"default\"/> value.</exception>");
        sb.AppendLine("[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]");
        sb.AppendLine($"public static explicit operator {backingType}({info.TypeName} value) =>");
        sb.AppendLine($"    value.IsDefault ? throw new global::System.InvalidOperationException(\"Cannot convert a default {info.TypeName} to {backingType}. Check IsDefault before casting.\") : value._value;");
        sb.AppendLine();

        sb.AppendLine($"/// <summary>Explicitly converts a raw <c>{backingType.Replace("global::", "")}</c> to a <see cref=\"{info.TypeName}\"/>, enforcing all validation rules.</summary>");
        sb.AppendLine($"/// <param name=\"value\">The raw temporal value to convert.</param>");
        sb.AppendLine($"/// <returns>A validated <see cref=\"{info.TypeName}\"/> wrapping <paramref name=\"value\"/>.</returns>");
        sb.AppendLine($"/// <exception cref=\"{opDateExType}\"><paramref name=\"value\"/> fails domain validation rules.</exception>");
        sb.AppendLine($"public static explicit operator {info.TypeName}({backingType} value) => Create(value);");
        sb.AppendLine();
    }

    private static void GenerateComparison(SourceBuilder sb, DatePrimitiveTypeInfo info)
    {
        EricksonLopez.DomainPrimitives.Generators.Shared.ComparisonTemplate.GenerateComparison(sb, info.TypeName, isStringBacked: false);
    }

    private static void GenerateShortcutMethods(SourceBuilder sb, DatePrimitiveTypeInfo info)
    {
        if (info.DomainShortcut == "BirthDate")
        {
            sb.AppendLine("// ─── BirthDate Helpers ───────────────────────────────────────────");
            sb.AppendLine();
            sb.AppendLine("#if NET8_0_OR_GREATER");
            sb.AppendLine("/// <summary>Gets the calculated age in completed years relative to the current UTC date.</summary>");
            sb.AppendLine("/// <exception cref=\"global::System.InvalidOperationException\">The instance is the uninitialized <see langword=\"default\"/> value.</exception>");
            sb.AppendLine("public int Age => GetAge(null);");
            sb.AppendLine();
            sb.AppendLine("/// <summary>Calculates the age in completed years relative to the UTC date provided by <paramref name=\"timeProvider\"/>.</summary>");
            sb.AppendLine("/// <param name=\"timeProvider\">The <see cref=\"global::System.TimeProvider\"/> used to obtain the current UTC date, or <see langword=\"null\"/> to use <see cref=\"global::System.TimeProvider.System\"/>.</param>");
            sb.AppendLine("/// <returns>The non-negative age in completed years.</returns>");
            sb.AppendLine("/// <exception cref=\"global::System.InvalidOperationException\">The instance is the uninitialized <see langword=\"default\"/> value.</exception>");
            sb.AppendLine("public int GetAge(global::System.TimeProvider? timeProvider = null)");
            sb.OpenBrace();
            sb.AppendLine($"if (IsDefault) throw new global::System.InvalidOperationException(\"Cannot compute Age on a default instance of {info.TypeName}.\");");
            sb.AppendLine("var today = global::System.DateOnly.FromDateTime((timeProvider ?? global::System.TimeProvider.System).GetUtcNow().UtcDateTime);");
            sb.AppendLine("var age = today.Year - _value.Year;");
            sb.AppendLine("if (_value > today.AddYears(-age)) age--;");
            sb.AppendLine("return age;");
            sb.CloseBrace();
            sb.AppendLine("#else");
            sb.AppendLine("/// <summary>Gets the calculated age in completed years relative to the current UTC date.</summary>");
            sb.AppendLine("/// <exception cref=\"global::System.InvalidOperationException\">The instance is the uninitialized <see langword=\"default\"/> value.</exception>");
            sb.AppendLine("public int Age");
            sb.OpenBrace();
            sb.AppendLine("get");
            sb.OpenBrace();
            sb.AppendLine($"if (IsDefault) throw new global::System.InvalidOperationException(\"Cannot compute Age on a default instance of {info.TypeName}.\");");
            sb.AppendLine("var today = global::System.DateOnly.FromDateTime(global::System.DateTime.UtcNow);");
            sb.AppendLine("var age = today.Year - _value.Year;");
            sb.AppendLine("if (_value > today.AddYears(-age)) age--;");
            sb.AppendLine("return age;");
            sb.CloseBrace();
            sb.CloseBrace();
            sb.AppendLine("#endif");
            sb.AppendLine();
        }
        else if (info.DomainShortcut == "ExpirationDate")
        {
            sb.AppendLine("// ─── Expiration Helpers ──────────────────────────────────────────");
            sb.AppendLine();
            sb.AppendLine("#if NET8_0_OR_GREATER");
            sb.AppendLine("/// <summary>Determines whether this expiration date is in the past relative to the current UTC date.</summary>");
            sb.AppendLine("/// <returns><see langword=\"true\"/> if the expiration date has passed; otherwise, <see langword=\"false\"/>.</returns>");
            sb.AppendLine("/// <exception cref=\"global::System.InvalidOperationException\">The instance is the uninitialized <see langword=\"default\"/> value.</exception>");
            sb.AppendLine("public bool IsExpired() => IsExpired(null);");
            sb.AppendLine("/// <summary>Determines whether this expiration date is in the past relative to the UTC date provided by <paramref name=\"timeProvider\"/>.</summary>");
            sb.AppendLine("/// <param name=\"timeProvider\">The <see cref=\"global::System.TimeProvider\"/> used to obtain the current UTC date, or <see langword=\"null\"/> to use <see cref=\"global::System.TimeProvider.System\"/>.</param>");
            sb.AppendLine("/// <returns><see langword=\"true\"/> if the expiration date has passed; otherwise, <see langword=\"false\"/>.</returns>");
            sb.AppendLine("/// <exception cref=\"global::System.InvalidOperationException\">The instance is the uninitialized <see langword=\"default\"/> value.</exception>");
            sb.AppendLine("public bool IsExpired(global::System.TimeProvider? timeProvider)");
            sb.OpenBrace();
            sb.AppendLine($"if (IsDefault) throw new global::System.InvalidOperationException(\"Cannot evaluate IsExpired on a default instance of {info.TypeName}.\");");
            sb.AppendLine("return global::System.DateOnly.FromDateTime((timeProvider ?? global::System.TimeProvider.System).GetUtcNow().UtcDateTime) > _value;");
            sb.CloseBrace();
            sb.AppendLine();
            sb.AppendLine("/// <summary>Calculates the signed number of days remaining until this expiration date relative to the current UTC date.</summary>");
            sb.AppendLine("/// <returns>The number of days until expiration (negative if already expired).</returns>");
            sb.AppendLine("/// <exception cref=\"global::System.InvalidOperationException\">The instance is the uninitialized <see langword=\"default\"/> value.</exception>");
            sb.AppendLine("public int DaysUntilExpiration() => DaysUntilExpiration(null);");
            sb.AppendLine("/// <summary>Calculates the signed number of days remaining until this expiration date relative to <paramref name=\"timeProvider\"/>.</summary>");
            sb.AppendLine("/// <param name=\"timeProvider\">The <see cref=\"global::System.TimeProvider\"/> used to obtain the current UTC date, or <see langword=\"null\"/> to use <see cref=\"global::System.TimeProvider.System\"/>.</param>");
            sb.AppendLine("/// <returns>The number of days until expiration (negative if already expired).</returns>");
            sb.AppendLine("/// <exception cref=\"global::System.InvalidOperationException\">The instance is the uninitialized <see langword=\"default\"/> value.</exception>");
            sb.AppendLine("public int DaysUntilExpiration(global::System.TimeProvider? timeProvider)");
            sb.OpenBrace();
            sb.AppendLine($"if (IsDefault) throw new global::System.InvalidOperationException(\"Cannot evaluate DaysUntilExpiration on a default instance of {info.TypeName}.\");");
            sb.AppendLine("var today = global::System.DateOnly.FromDateTime((timeProvider ?? global::System.TimeProvider.System).GetUtcNow().UtcDateTime);");
            sb.AppendLine("return _value.DayNumber - today.DayNumber;");
            sb.CloseBrace();
            sb.AppendLine("#else");
            sb.AppendLine("/// <summary>Determines whether this expiration date is in the past relative to the current UTC date.</summary>");
            sb.AppendLine("/// <returns><see langword=\"true\"/> if the expiration date has passed; otherwise, <see langword=\"false\"/>.</returns>");
            sb.AppendLine("/// <exception cref=\"global::System.InvalidOperationException\">The instance is the uninitialized <see langword=\"default\"/> value.</exception>");
            sb.AppendLine("public bool IsExpired()");
            sb.OpenBrace();
            sb.AppendLine($"if (IsDefault) throw new global::System.InvalidOperationException(\"Cannot evaluate IsExpired on a default instance of {info.TypeName}.\");");
            sb.AppendLine("return global::System.DateOnly.FromDateTime(global::System.DateTime.UtcNow) > _value;");
            sb.CloseBrace();
            sb.AppendLine();
            sb.AppendLine("/// <summary>Calculates the signed number of days remaining until this expiration date relative to the current UTC date.</summary>");
            sb.AppendLine("/// <returns>The number of days until expiration (negative if already expired).</returns>");
            sb.AppendLine("/// <exception cref=\"global::System.InvalidOperationException\">The instance is the uninitialized <see langword=\"default\"/> value.</exception>");
            sb.AppendLine("public int DaysUntilExpiration()");
            sb.OpenBrace();
            sb.AppendLine($"if (IsDefault) throw new global::System.InvalidOperationException(\"Cannot evaluate DaysUntilExpiration on a default instance of {info.TypeName}.\");");
            sb.AppendLine("var today = global::System.DateOnly.FromDateTime(global::System.DateTime.UtcNow);");
            sb.AppendLine("return _value.DayNumber - today.DayNumber;");
            sb.CloseBrace();
            sb.AppendLine("#endif");
            sb.AppendLine();
        }
        else if (info.DomainShortcut == "Quarter")
        {
            sb.AppendLine("// ─── Quarter Helpers ─────────────────────────────────────────────");
            sb.AppendLine();
            sb.AppendLine("/// <summary>Gets the one-based calendar quarter number (<c>1</c>–<c>4</c>) represented by this instance.</summary>");
            sb.AppendLine("/// <exception cref=\"global::System.InvalidOperationException\">The instance is the uninitialized <see langword=\"default\"/> value.</exception>");
            sb.AppendLine($"public int QuarterNumber => IsDefault ? throw new global::System.InvalidOperationException(\"Cannot access QuarterNumber on a default instance of {info.TypeName}.\") : ((_value.Month - 1) / 3) + 1;");
            sb.AppendLine();
        }
    }

    private static void GenerateTypeConverter(SourceBuilder sb, DatePrimitiveTypeInfo info)
    {
        var backingType = QualifyDateBackingType(info.BackingTypeName);
        sb.AppendLine("// ─── TypeConverter ───────────────────────────────────────────────");
        sb.AppendLine();
        sb.AppendLine($"/// <summary>Provides <see cref=\"global::System.ComponentModel.TypeConverter\"/> support for <see cref=\"{info.TypeName}\"/>.</summary>");
        sb.AppendLine($"public sealed class {info.TypeName}TypeConverter : global::System.ComponentModel.TypeConverter");
        sb.OpenBrace();
        sb.AppendLine($"/// <summary>Determines whether this converter can convert from <paramref name=\"sourceType\"/>.</summary>");
        sb.AppendLine("/// <param name=\"context\">An optional format context.</param>");
        sb.AppendLine("/// <param name=\"sourceType\">The source CLR type to convert from.</param>");
        sb.AppendLine("/// <returns><see langword=\"true\"/> if conversion is supported; otherwise, <see langword=\"false\"/>.</returns>");
        sb.AppendLine($"public override bool CanConvertFrom(global::System.ComponentModel.ITypeDescriptorContext? context, global::System.Type sourceType) => sourceType == typeof(string) || sourceType == typeof({backingType}) || base.CanConvertFrom(context, sourceType);");
        sb.AppendLine("/// <summary>Converts <paramref name=\"value\"/> into a validated <see cref=\"" + info.TypeName + "\"/> instance.</summary>");
        sb.AppendLine("/// <param name=\"context\">An optional format context.</param>");
        sb.AppendLine("/// <param name=\"culture\">An optional culture used when parsing string values.</param>");
        sb.AppendLine("/// <param name=\"value\">The value to convert.</param>");
        sb.AppendLine("/// <returns>The converted object.</returns>");
        sb.AppendLine($"public override object? ConvertFrom(global::System.ComponentModel.ITypeDescriptorContext? context, global::System.Globalization.CultureInfo? culture, object value)");
        sb.OpenBrace();
        sb.AppendLine($"if (value is string s) return Parse(s, culture);");
        sb.AppendLine($"if (value is {backingType} v) return Create(v);");
        sb.AppendLine($"return base.ConvertFrom(context, culture, value);");
        sb.CloseBrace();
        sb.AppendLine($"/// <summary>Determines whether this converter can convert to <paramref name=\"destinationType\"/>.</summary>");
        sb.AppendLine("/// <param name=\"context\">An optional format context.</param>");
        sb.AppendLine("/// <param name=\"destinationType\">The target CLR type to convert to.</param>");
        sb.AppendLine("/// <returns><see langword=\"true\"/> if conversion is supported; otherwise, <see langword=\"false\"/>.</returns>");
        sb.AppendLine($"public override bool CanConvertTo(global::System.ComponentModel.ITypeDescriptorContext? context, global::System.Type? destinationType) => destinationType == typeof(string) || destinationType == typeof({backingType}) || base.CanConvertTo(context, destinationType);");
        sb.AppendLine("/// <summary>Converts a <see cref=\"" + info.TypeName + "\"/> instance into the specified <paramref name=\"destinationType\"/>.</summary>");
        sb.AppendLine("/// <param name=\"context\">An optional format context.</param>");
        sb.AppendLine("/// <param name=\"culture\">An optional culture.</param>");
        sb.AppendLine("/// <param name=\"value\">The value to convert.</param>");
        sb.AppendLine("/// <param name=\"destinationType\">The target CLR type.</param>");
        sb.AppendLine("/// <returns>The converted value.</returns>");
        sb.AppendLine($"public override object? ConvertTo(global::System.ComponentModel.ITypeDescriptorContext? context, global::System.Globalization.CultureInfo? culture, object? value, global::System.Type destinationType)");
        sb.OpenBrace();
        sb.AppendLine($"if (value is {info.TypeName} instance)");
        sb.OpenBrace();
        sb.AppendLine($"if (destinationType == typeof(string)) return instance.ToString();");
        sb.AppendLine($"if (destinationType == typeof({backingType})) return instance.Value;");
        sb.CloseBrace();
        sb.AppendLine($"return base.ConvertTo(context, culture, value, destinationType);");
        sb.CloseBrace();
        sb.CloseBrace();
        sb.AppendLine();
    }
}










