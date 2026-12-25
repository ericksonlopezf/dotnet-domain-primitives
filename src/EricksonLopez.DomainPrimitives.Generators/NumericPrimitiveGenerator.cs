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
internal sealed class NumericPrimitiveGenerator : IIncrementalGenerator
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
            var source = GenerateNumericPrimitive(info);
            var hintName = EricksonLopez.DomainPrimitives.Internal.GeneratorSharedCatalog.BuildHintName(info.Namespace, info.ContainingTypes.Values, info.TypeName);
            spc.AddSource(hintName, source);
        });
    }

    internal static NumericPrimitiveTypeInfo? ExtractTypeInfo(
        SemanticModel semanticModel,
        RecordDeclarationSyntax recordSyntax,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var typeSymbol = (INamedTypeSymbol)semanticModel.GetDeclaredSymbol(recordSyntax, ct)!;

        var attributes = typeSymbol.GetAttributes();

        string? domainShortcut = null;
        string? backingTypeName = null;

        bool allowAddition = false;
        bool allowSubtraction = false;
        bool allowScalarMultiplication = false;
        bool allowScalarDivision = false;
        bool allowNegation = false;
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
            if (attrName == "MoneyAttribute") domainShortcut = "Money";
            else if (attrName == "PercentageAttribute") domainShortcut = "Percentage";
            else if (attrName == "LatitudeAttribute") domainShortcut = "Latitude";
            else if (attrName == "LongitudeAttribute") domainShortcut = "Longitude";
            else if (attrName == "AgeAttribute") domainShortcut = "Age";
            else if (attrName == "WeightAttribute") domainShortcut = "Weight";
            else if (attrName == "HeightAttribute") domainShortcut = "Height";
            else if (attrName == "DistanceAttribute") domainShortcut = "Distance";
            else if (attrName == "TemperatureAttribute") domainShortcut = "Temperature";
            else if (attrName == "ScoreAttribute") domainShortcut = "Score";
            else if (attrName == "QuantityAttribute") domainShortcut = "Quantity";
            else if (attrName == "PriceAttribute") domainShortcut = "Price";
            else if (attrName == "TaxRateAttribute") domainShortcut = "TaxRate";
            else if (attrName == "DiscountAttribute") domainShortcut = "Discount";
            else if (attrName == "RatingAttribute") domainShortcut = "Rating";
            else if (attr.AttributeClass is { IsGenericType: true } ac &&
                     ac.OriginalDefinition.Name == "NumericPrimitiveAttribute")
            {
                backingTypeName = GeneratorHelpers.ResolveSpecialType(ac.TypeArguments[0]);
                if (backingTypeName == "System.Half")
                    backingTypeName = "global::System.Half";

                foreach (var named in attr.NamedArguments)
                {
                    if (named.Key == "Operations" && named.Value.Value is int p)
                    {
                        allowAddition = (p & 1) != 0;
                        allowSubtraction = (p & 2) != 0;
                        allowScalarMultiplication = (p & 4) != 0;
                        allowScalarDivision = (p & 8) != 0;
                        allowNegation = (p & 16) != 0;
                    }
                }
            }
        }

        if (backingTypeName is null && domainShortcut is null)
            return null;

        double? rangeMin = null;
        double? rangeMax = null;
        bool rangeMinExclusive = false;
        bool rangeMaxExclusive = false;
        string? rangeStringMin = null;
        string? rangeStringMax = null;
        string? rangeErrorCode = null;
        string? rangeErrorMessage = null;

        foreach (var attr in attributes)
        {
            var attrName = attr.AttributeClass?.Name;
            if (attrName is "RangeAttribute" or "PrimitiveRangeAttribute")
            {
                if (attr.ConstructorArguments.Length >= 2)
                {
                    if (attr.ConstructorArguments[0].Type?.SpecialType == SpecialType.System_String)
                    {
                        rangeStringMin = SanitizeNumericLiteral(attr.ConstructorArguments[0].Value as string);
                        rangeStringMax = SanitizeNumericLiteral(attr.ConstructorArguments[1].Value as string);
                    }
                    else
                    {
                        try
                        {
                            var v0 = attr.ConstructorArguments[0].Value;
                            var v1 = attr.ConstructorArguments[1].Value;
                            if (v0 is long l0 && (l0 == long.MinValue || l0 == long.MaxValue || Math.Abs(l0) > 9007199254740992L))
                                rangeStringMin = l0.ToString(System.Globalization.CultureInfo.InvariantCulture);
                            else if (v0 is ulong ul0 && ul0 > 9007199254740992UL)
                                rangeStringMin = ul0.ToString(System.Globalization.CultureInfo.InvariantCulture);
                            else if (v0 is not null)
                                rangeMin = Convert.ToDouble(v0, System.Globalization.CultureInfo.InvariantCulture);

                            if (v1 is long l1 && (l1 == long.MinValue || l1 == long.MaxValue || Math.Abs(l1) > 9007199254740992L))
                                rangeStringMax = l1.ToString(System.Globalization.CultureInfo.InvariantCulture);
                            else if (v1 is ulong ul1 && ul1 > 9007199254740992UL)
                                rangeStringMax = ul1.ToString(System.Globalization.CultureInfo.InvariantCulture);
                            else if (v1 is not null)
                                rangeMax = Convert.ToDouble(v1, System.Globalization.CultureInfo.InvariantCulture);
                        }
                        catch
                        {
                            // Fallback if conversion fails
                        }
                    }
                }
                foreach (var named in attr.NamedArguments)
                {
                    if (named.Key == "MinExclusive" && named.Value.Value is bool me) rangeMinExclusive = me;
                    if (named.Key == "MaxExclusive" && named.Value.Value is bool mx) rangeMaxExclusive = mx;
                    if (named.Key == "StringMin" && named.Value.Value is string smn) rangeStringMin = SanitizeNumericLiteral(smn);
                    if (named.Key == "StringMax" && named.Value.Value is string smx) rangeStringMax = SanitizeNumericLiteral(smx);
                    if (named.Key == "ErrorCode" && named.Value.Value is string rec) rangeErrorCode = rec;
                    if (named.Key == "ErrorMessage" && named.Value.Value is string rem) rangeErrorMessage = rem;
                }
            }
        }

        if (domainShortcut == "Money")
        {
            backingTypeName ??= "decimal";
            allowAddition = true;
            allowSubtraction = true;
            allowScalarMultiplication = true;
            allowScalarDivision = true;

            double min = 0;
            double max = double.MaxValue;
            foreach (var attr in attributes)
            {
                if (attr.AttributeClass?.Name == "MoneyAttribute")
                {
                    if (attr.ConstructorArguments.Length >= 2 && attr.ConstructorArguments[1].Value is double mnCtor)
                        min = mnCtor;
                    if (attr.ConstructorArguments.Length >= 3 && attr.ConstructorArguments[2].Value is double mxCtor)
                        max = mxCtor;

                    foreach (var named in attr.NamedArguments)
                    {
                        if (named.Key == "Min" && named.Value.Value is double mn) min = mn;
                        if (named.Key == "Max" && named.Value.Value is double mx) max = mx;
                    }
                }
            }
            rangeMin ??= min;
            rangeMax ??= max;
        }
        else if (domainShortcut == "Percentage")
        {
            backingTypeName ??= "decimal";
            double min = 0;
            double max = 100;
            foreach (var attr in attributes)
            {
                if (attr.AttributeClass?.Name == "PercentageAttribute")
                {
                    foreach (var named in attr.NamedArguments)
                    {
                        if (named.Key == "Min" && named.Value.Value is double mn) min = mn;
                        if (named.Key == "Max" && named.Value.Value is double mx) max = mx;
                    }
                }
            }
            rangeMin ??= min;
            rangeMax ??= max;
        }
        else if (domainShortcut == "Latitude")
        {
            backingTypeName ??= "double";
            rangeMin ??= -90;
            rangeMax ??= 90;
        }
        else if (domainShortcut == "Longitude")
        {
            backingTypeName ??= "double";
            rangeMin ??= -180;
            rangeMax ??= 180;
        }
        else if (domainShortcut == "Age")
        {
            backingTypeName ??= "int";
            rangeMin ??= 0;
            rangeMax ??= 150;
        }
        int? scale = null;
        if (domainShortcut == "Rating")
        {
            backingTypeName ??= "decimal";
            double min = 0;
            double max = 5;
            int scaleVal = 1;
            foreach (var attr in attributes)
            {
                if (attr.AttributeClass?.Name == "RatingAttribute")
                {
                    foreach (var named in attr.NamedArguments)
                    {
                        if (named.Key == "Min" && named.Value.Value is double mn) min = mn;
                        if (named.Key == "Max" && named.Value.Value is double mx) max = mx;
                        if (named.Key == "Scale" && named.Value.Value is int sc) scaleVal = sc;
                    }
                }
            }
            rangeMin ??= min;
            rangeMax ??= max;
            scale = scaleVal;
        }
        else if (domainShortcut == "Price")
        {
            backingTypeName ??= "decimal";
            allowAddition = true;
            allowSubtraction = true;
            double min = 0, max = double.MaxValue;
            foreach (var attr in attributes)
            {
                if (attr.AttributeClass?.Name == "PriceAttribute")
                {
                    foreach (var named in attr.NamedArguments)
                    {
                        if (named.Key == "Min" && named.Value.Value is not null) min = Convert.ToDouble(named.Value.Value, System.Globalization.CultureInfo.InvariantCulture);
                        if (named.Key == "Max" && named.Value.Value is not null) max = Convert.ToDouble(named.Value.Value, System.Globalization.CultureInfo.InvariantCulture);
                    }
                }
            }
            rangeMin ??= min;
            rangeMax ??= max;
        }
        else if (domainShortcut == "TaxRate")
        {
            backingTypeName ??= "decimal";
            double min = 0, max = 100;
            foreach (var attr in attributes)
            {
                if (attr.AttributeClass?.Name == "TaxRateAttribute")
                {
                    foreach (var named in attr.NamedArguments)
                    {
                        if (named.Key == "Min" && named.Value.Value is not null) min = Convert.ToDouble(named.Value.Value, System.Globalization.CultureInfo.InvariantCulture);
                        if (named.Key == "Max" && named.Value.Value is not null) max = Convert.ToDouble(named.Value.Value, System.Globalization.CultureInfo.InvariantCulture);
                    }
                }
            }
            rangeMin ??= min;
            rangeMax ??= max;
        }
        else if (domainShortcut == "Discount")
        {
            backingTypeName ??= "decimal";
            double min = 0, max = 100;
            foreach (var attr in attributes)
            {
                if (attr.AttributeClass?.Name == "DiscountAttribute")
                {
                    foreach (var named in attr.NamedArguments)
                    {
                        if (named.Key == "Min" && named.Value.Value is not null) min = Convert.ToDouble(named.Value.Value, System.Globalization.CultureInfo.InvariantCulture);
                        if (named.Key == "Max" && named.Value.Value is not null) max = Convert.ToDouble(named.Value.Value, System.Globalization.CultureInfo.InvariantCulture);
                    }
                }
            }
            rangeMin ??= min;
            rangeMax ??= max;
        }
        else if (domainShortcut == "Score")
        {
            backingTypeName ??= "int";
            double min = 0, max = 100;
            foreach (var attr in attributes)
            {
                if (attr.AttributeClass?.Name == "ScoreAttribute")
                {
                    foreach (var named in attr.NamedArguments)
                    {
                        if (named.Key == "Min" && named.Value.Value is not null) min = Convert.ToDouble(named.Value.Value, System.Globalization.CultureInfo.InvariantCulture);
                        if (named.Key == "Max" && named.Value.Value is not null) max = Convert.ToDouble(named.Value.Value, System.Globalization.CultureInfo.InvariantCulture);
                    }
                }
            }
            rangeMin ??= min;
            rangeMax ??= max;
        }
        else if (domainShortcut == "Quantity")
        {
            backingTypeName ??= "int";
            allowAddition = true;
            allowSubtraction = true;
            double min = 0, max = int.MaxValue;
            foreach (var attr in attributes)
            {
                if (attr.AttributeClass?.Name == "QuantityAttribute")
                {
                    foreach (var named in attr.NamedArguments)
                    {
                        if (named.Key == "Min" && named.Value.Value is not null) min = Convert.ToDouble(named.Value.Value, System.Globalization.CultureInfo.InvariantCulture);
                        if (named.Key == "Max" && named.Value.Value is not null) max = Convert.ToDouble(named.Value.Value, System.Globalization.CultureInfo.InvariantCulture);
                    }
                }
            }
            rangeMin ??= min;
            rangeMax ??= max;
        }
        else if (domainShortcut == "Weight")
        {
            backingTypeName ??= "double";
            double min = 0, max = 1000;
            foreach (var attr in attributes)
            {
                if (attr.AttributeClass?.Name == "WeightAttribute")
                {
                    foreach (var named in attr.NamedArguments)
                    {
                        if (named.Key == "Min" && named.Value.Value is not null) min = Convert.ToDouble(named.Value.Value, System.Globalization.CultureInfo.InvariantCulture);
                        if (named.Key == "Max" && named.Value.Value is not null) max = Convert.ToDouble(named.Value.Value, System.Globalization.CultureInfo.InvariantCulture);
                    }
                }
            }
            rangeMin ??= min;
            rangeMax ??= max;
        }
        else if (domainShortcut == "Height")
        {
            backingTypeName ??= "double";
            double min = 0, max = 300;
            foreach (var attr in attributes)
            {
                if (attr.AttributeClass?.Name == "HeightAttribute")
                {
                    foreach (var named in attr.NamedArguments)
                    {
                        if (named.Key == "Min" && named.Value.Value is not null) min = Convert.ToDouble(named.Value.Value, System.Globalization.CultureInfo.InvariantCulture);
                        if (named.Key == "Max" && named.Value.Value is not null) max = Convert.ToDouble(named.Value.Value, System.Globalization.CultureInfo.InvariantCulture);
                    }
                }
            }
            rangeMin ??= min;
            rangeMax ??= max;
        }
        else if (domainShortcut == "Distance")
        {
            backingTypeName ??= "double";
            double min = 0, max = double.MaxValue;
            foreach (var attr in attributes)
            {
                if (attr.AttributeClass?.Name == "DistanceAttribute")
                {
                    foreach (var named in attr.NamedArguments)
                    {
                        if (named.Key == "Min" && named.Value.Value is not null) min = Convert.ToDouble(named.Value.Value, System.Globalization.CultureInfo.InvariantCulture);
                        if (named.Key == "Max" && named.Value.Value is not null) max = Convert.ToDouble(named.Value.Value, System.Globalization.CultureInfo.InvariantCulture);
                    }
                }
            }
            rangeMin ??= min;
            rangeMax ??= max;
        }
        else if (domainShortcut == "Temperature")
        {
            backingTypeName ??= "double";
            double min = -273.15, max = double.MaxValue;
            foreach (var attr in attributes)
            {
                if (attr.AttributeClass?.Name == "TemperatureAttribute")
                {
                    foreach (var named in attr.NamedArguments)
                    {
                        if (named.Key == "Min" && named.Value.Value is not null) min = Convert.ToDouble(named.Value.Value, System.Globalization.CultureInfo.InvariantCulture);
                        if (named.Key == "Max" && named.Value.Value is not null) max = Convert.ToDouble(named.Value.Value, System.Globalization.CultureInfo.InvariantCulture);
                    }
                }
            }
            rangeMin ??= min;
            rangeMax ??= max;
        }

        if (backingTypeName is null) return null;

        var containingList = EricksonLopez.DomainPrimitives.Internal.GeneratorSharedCatalog.ExtractContainingTypeDeclarations(typeSymbol);

        var defaults = GeneratorHelpers.ExtractAssemblyDefaults(semanticModel.Compilation);

        return new NumericPrimitiveTypeInfo(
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
            AllowAddition: allowAddition,
            AllowSubtraction: allowSubtraction,
            AllowScalarMultiplication: allowScalarMultiplication,
            AllowScalarDivision: allowScalarDivision,
            AllowNegation: allowNegation,
            RangeMin: rangeMin,
            RangeMax: rangeMax,
            RangeMinExclusive: rangeMinExclusive,
            RangeMaxExclusive: rangeMaxExclusive,
            DomainShortcut: domainShortcut,
            Scale: scale,
            RangeStringMin: rangeStringMin,
            RangeStringMax: rangeStringMax,
            CustomExceptionType: defaults.ExceptionTypeFullName,
            CustomValidators: new EquatableArray<string>(customValidators.ToImmutable()),
            RangeErrorCode: rangeErrorCode,
            RangeErrorMessage: rangeErrorMessage);
    }



    internal static string GenerateNumericPrimitive(NumericPrimitiveTypeInfo info)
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


        sb.AppendLine("[global::System.CodeDom.Compiler.GeneratedCode(\"EricksonLopez.DomainPrimitives.Generators\", \"4.0.0\")]");
        sb.AppendLine($"[global::System.Text.Json.Serialization.JsonConverter(typeof({info.TypeName}JsonConverter))]");
        sb.AppendLine($"[global::System.ComponentModel.TypeConverter(typeof({info.TypeName}TypeConverter))]");
        sb.AppendLine($"[global::System.Diagnostics.DebuggerDisplay(\"{{{info.TypeName}}}({{IsDefault ? \\\"<default>\\\" : _value}})\")]");
        sb.AppendLine($"[global::System.Diagnostics.DebuggerTypeProxy(typeof({info.TypeName}DebugView))]");
        sb.AppendLine($"[global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Auto)]");
        sb.AppendLine("[global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]");
        sb.AppendLine("[global::System.Diagnostics.DebuggerStepThrough]");
        sb.AppendLine($"{info.Accessibility} readonly partial record struct {info.TypeName} :");
        sb.IncreaseIndent();
        sb.AppendLine($"global::EricksonLopez.DomainPrimitives.IDomainPrimitive<{info.TypeName}, {info.BackingTypeName}>,");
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
        var opInterfaces = new List<string>
        {
            $"global::System.Numerics.IEqualityOperators<{info.TypeName}, {info.TypeName}, bool>",
            $"global::System.Numerics.IComparisonOperators<{info.TypeName}, {info.TypeName}, bool>"
        };
        if (info.AllowAddition) opInterfaces.Add($"global::System.Numerics.IAdditionOperators<{info.TypeName}, {info.TypeName}, {info.TypeName}>");
        if (info.AllowSubtraction) opInterfaces.Add($"global::System.Numerics.ISubtractionOperators<{info.TypeName}, {info.TypeName}, {info.TypeName}>");
        if (info.AllowScalarMultiplication) opInterfaces.Add($"global::System.Numerics.IMultiplyOperators<{info.TypeName}, {info.BackingTypeName}, {info.TypeName}>");
        if (info.AllowScalarDivision) opInterfaces.Add($"global::System.Numerics.IDivisionOperators<{info.TypeName}, {info.BackingTypeName}, {info.TypeName}>");
        if (info.AllowNegation) opInterfaces.Add($"global::System.Numerics.IUnaryNegationOperators<{info.TypeName}, {info.TypeName}>");
        for (int i = 0; i < opInterfaces.Count; i++)
        {
            string suffix = i < opInterfaces.Count - 1 ? "," : string.Empty;
            sb.AppendLine(opInterfaces[i] + suffix);
        }
        sb.DecreaseIndent();
        sb.OpenBrace();

        // Backing field
        sb.AppendLine($"private readonly {info.BackingTypeName} _value;");
        sb.AppendLine("private readonly bool _isInitialized;");
        sb.AppendLine();

        sb.AppendLine("/// <summary>Gets a value indicating whether this instance was created via <see langword=\"default\"/> rather than a factory method.</summary>");
        sb.AppendLine($"public bool IsDefault => !_isInitialized;");
        sb.AppendLine();
        sb.AppendLine($"/// <summary>Gets the underlying validated <c>{info.BackingTypeName.Replace("global::", "")}</c> value.</summary>");
        sb.AppendLine("/// <exception cref=\"global::System.InvalidOperationException\">The instance is the uninitialized <see langword=\"default\"/> value.</exception>");
        sb.AppendLine($"public {info.BackingTypeName} Value");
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

        // Error Constants
        sb.AppendLine($"/// <summary>Defines canonical validation error codes for <see cref=\"{info.TypeName}\"/>.</summary>");
        sb.AppendLine("public static class Errors");
        sb.OpenBrace();
        sb.AppendLine("/// <summary>Error code emitted when a required input value is <see langword=\"null\"/>.</summary>");
        sb.AppendLine("public const string NullInput = \"NULL_INPUT\";");
        sb.AppendLine("/// <summary>Error code emitted when the numeric value falls outside the configured range bounds.</summary>");
        sb.AppendLine("public const string Range = \"RANGE\";");
        sb.AppendLine("/// <summary>Error code emitted when a custom domain invariant fails.</summary>");
        sb.AppendLine("public const string Invariant = \"INVARIANT\";");
        sb.CloseBrace();
        sb.AppendLine();

        sb.AppendLine($"private {info.TypeName}({info.BackingTypeName} value)");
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

        EricksonLopez.DomainPrimitives.Generators.Shared.ComparisonTemplate.GenerateComparison(sb, info.TypeName, isStringBacked: false);
        EricksonLopez.DomainPrimitives.Generators.Shared.TypeConverterTemplate.GenerateTypeConverter(sb, info.TypeName, info.BackingTypeName);

        sb.AppendLine($"private sealed class {info.TypeName}DebugView");
        sb.OpenBrace();
        sb.AppendLine($"private readonly {info.TypeName} _t;");
        sb.AppendLine($"public {info.TypeName}DebugView({info.TypeName} t) => _t = t;");
        sb.AppendLine("public string Value => _t.IsDefault ? \"default\" : _t.Value.ToString();");
        sb.CloseBrace();

        GeneratorHelpers.GenerateJsonConverter(sb, info.TypeName, info.BackingTypeName);
        sb.CloseBrace();

        foreach (var _ in info.ContainingTypes.Values)
        {
            sb.CloseBrace();
        }

        return sb.ToString();
    }

    private static void GenerateValidation(SourceBuilder sb, NumericPrimitiveTypeInfo info)
    {
        sb.AppendLine("// ─── Validation ─────────────────────────────────────────────────");
        sb.AppendLine();

        sb.AppendLine("[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]");
        sb.AppendLine($"private static void Validate({info.BackingTypeName} value)");
        sb.OpenBrace();
        sb.AppendLine($"var error = TryValidate(value);");
        sb.AppendLine($"if (error.IsError)");
        sb.OpenBrace();
        if (!string.IsNullOrEmpty(info.CustomExceptionType))
        {
            sb.AppendLine($"throw new {info.CustomExceptionType}(error.Message);");
        }
        else
        {
            sb.AppendLine($"throw new global::EricksonLopez.DomainPrimitives.DomainPrimitiveValidationException(error);");
        }
        sb.CloseBrace();
        sb.CloseBrace();
        sb.AppendLine();

        sb.AppendLine("[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]");
        sb.AppendLine($"private static global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError TryValidate({info.BackingTypeName} value)");
        sb.OpenBrace();

        if (info.BackingTypeName == "double")
        {
            sb.AppendLine("if (double.IsNaN(value) || double.IsInfinity(value))");
            sb.IncreaseIndent();
            sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"RANGE\", $\"{info.TypeName} cannot be NaN or Infinity.\");");
            sb.DecreaseIndent();
        }
        else if (info.BackingTypeName == "float")
        {
            sb.AppendLine("if (float.IsNaN(value) || float.IsInfinity(value))");
            sb.IncreaseIndent();
            sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"RANGE\", $\"{info.TypeName} cannot be NaN or Infinity.\");");
            sb.DecreaseIndent();
        }
        else if (info.BackingTypeName is "Half" or "System.Half" or "global::System.Half")
        {
            sb.AppendLine("if (global::System.Half.IsNaN(value) || global::System.Half.IsInfinity(value))");
            sb.IncreaseIndent();
            sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"RANGE\", $\"{info.TypeName} cannot be NaN or Infinity.\");");
            sb.DecreaseIndent();
        }

        var rangeCodeLit = Microsoft.CodeAnalysis.CSharp.SymbolDisplay.FormatLiteral(info.RangeErrorCode ?? "RANGE", quote: true);
        var customRangeMsgLit = info.RangeErrorMessage is not null
            ? Microsoft.CodeAnalysis.CSharp.SymbolDisplay.FormatLiteral(info.RangeErrorMessage, quote: true)
            : null;

        if (info.RangeStringMin is not null)
        {
            var op = info.RangeMinExclusive ? "<=" : "<";
            var msg = info.RangeMinExclusive ? "greater than" : "at least";
            var literal = FormatStringBoundLiteral(info.RangeStringMin, info.BackingTypeName);
            var errMsgExpr = customRangeMsgLit ?? $"$\"{info.TypeName} must be {msg} {info.RangeStringMin}. Got {{value}}.\"";
            sb.AppendLine($"if (value {op} {literal})");
            sb.IncreaseIndent();
            sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError({rangeCodeLit}, {errMsgExpr});");
            sb.DecreaseIndent();
        }
        else if (info.RangeMin.HasValue)
        {
            var op = info.RangeMinExclusive ? "<=" : "<";
            var msg = info.RangeMinExclusive ? "greater than" : "at least";
            var minInv = FormatInvariantDouble(info.RangeMin.Value);
            var errMsgExpr = customRangeMsgLit ?? $"$\"{info.TypeName} must be {msg} {minInv}. Got {{value}}.\"";
            sb.AppendLine($"if (value {op} ({info.BackingTypeName}){minInv})");
            sb.IncreaseIndent();
            sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError({rangeCodeLit}, {errMsgExpr});");
            sb.DecreaseIndent();
        }

        if (info.RangeStringMax is not null)
        {
            var op = info.RangeMaxExclusive ? ">=" : ">";
            var msg = info.RangeMaxExclusive ? "less than" : "at most";
            var literal = FormatStringBoundLiteral(info.RangeStringMax, info.BackingTypeName);
            var errMsgExpr = customRangeMsgLit ?? $"$\"{info.TypeName} must be {msg} {info.RangeStringMax}. Got {{value}}.\"";
            sb.AppendLine($"if (value {op} {literal})");
            sb.IncreaseIndent();
            sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError({rangeCodeLit}, {errMsgExpr});");
            sb.DecreaseIndent();
        }
        else if (info.RangeMax.HasValue && info.RangeMax.Value != double.MaxValue)
        {
            var op = info.RangeMaxExclusive ? ">=" : ">";
            var msg = info.RangeMaxExclusive ? "less than" : "at most";
            const double decimalMaxAsDouble = 7.922816251426434e+28; // (double)decimal.MaxValue
            if (info.BackingTypeName == "decimal" && info.RangeMax.Value > decimalMaxAsDouble)
            {
                // The bound exceeds decimal representability — no check needed; all decimal values pass.
            }
            else
            {
                var maxInv = FormatInvariantDouble(info.RangeMax.Value);
                var errMsgExpr = customRangeMsgLit ?? $"$\"{info.TypeName} must be {msg} {maxInv}. Got {{value}}.\"";
                sb.AppendLine($"if (value {op} ({info.BackingTypeName}){maxInv})");
                sb.IncreaseIndent();
                sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError({rangeCodeLit}, {errMsgExpr});");
                sb.DecreaseIndent();
            }
        }


        if (info.Scale.HasValue)
        {
            if (info.BackingTypeName == "decimal")
            {
                sb.AppendLine($"if (global::System.Math.Round(value, {info.Scale.Value}) != value)");
            }
            else
            {
                sb.AppendLine($"if (global::System.Math.Round((double)value, {info.Scale.Value}) != (double)value)");
            }
            sb.IncreaseIndent();
            sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"FORMAT\", $\"{info.TypeName} must have at most {info.Scale.Value} decimal place(s).\");");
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

    private static void GenerateFactoryMethods(SourceBuilder sb, NumericPrimitiveTypeInfo info)
    {
        sb.AppendLine("// ─── Factory Methods ─────────────────────────────────────────────");
        sb.AppendLine();

        var createExceptionType = !string.IsNullOrEmpty(info.CustomExceptionType)
            ? (info.CustomExceptionType!.StartsWith("global::", StringComparison.Ordinal) ? info.CustomExceptionType : $"global::{info.CustomExceptionType}")
            : "global::EricksonLopez.DomainPrimitives.DomainPrimitiveValidationException";
        sb.AppendLine($"/// <summary>Creates a validated <see cref=\"{info.TypeName}\"/> instance from <paramref name=\"value\"/>.</summary>");
        sb.AppendLine("/// <param name=\"value\">The raw numeric value to validate.</param>");
        sb.AppendLine($"/// <returns>A validated <see cref=\"{info.TypeName}\"/> wrapping <paramref name=\"value\"/>.</returns>");
        sb.AppendLine($"/// <exception cref=\"{createExceptionType}\"><paramref name=\"value\"/> fails domain validation rules.</exception>");
        sb.AppendLine("[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]");
        sb.AppendLine($"public static {info.TypeName} Create({info.BackingTypeName} value)");
        sb.OpenBrace();
        sb.AppendLine("Validate(value);");
        sb.AppendLine($"return new {info.TypeName}(value);");
        sb.CloseBrace();
        sb.AppendLine();

        sb.AppendLine($"/// <summary>Attempts to create a validated <see cref=\"{info.TypeName}\"/> instance without throwing on validation failure.</summary>");
        sb.AppendLine("/// <param name=\"value\">The raw numeric value to validate.</param>");
        sb.AppendLine($"/// <param name=\"result\">When this method returns <see langword=\"true\"/>, contains the created <see cref=\"{info.TypeName}\"/>; otherwise, <see langword=\"default\"/>.</param>");
        sb.AppendLine("/// <param name=\"validationError\">When this method returns <see langword=\"false\"/>, contains the structured validation error; otherwise, <see cref=\"global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError.None\"/>.</param>");
        sb.AppendLine("/// <returns><see langword=\"true\"/> if <paramref name=\"value\"/> passed validation; otherwise, <see langword=\"false\"/>.</returns>");
        sb.AppendLine("[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]");
        sb.AppendLine($"public static bool TryCreate({info.BackingTypeName} value, out {info.TypeName} result, out global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError validationError)");
        sb.OpenBrace();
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
    }

    private static void GenerateParsing(SourceBuilder sb, NumericPrimitiveTypeInfo info)
    {
        sb.AppendLine("// ─── Parsing ─────────────────────────────────────────────────────");
        sb.AppendLine();

        sb.AppendLine($"/// <summary>Parses a string representation into a validated <see cref=\"{info.TypeName}\"/> using default formatting rules.</summary>");
        sb.AppendLine("/// <param name=\"s\">The string representation of the numeric value.</param>");
        sb.AppendLine($"/// <returns>A validated <see cref=\"{info.TypeName}\"/> parsed from <paramref name=\"s\"/>.</returns>");
        sb.AppendLine("/// <exception cref=\"global::System.FormatException\"><paramref name=\"s\"/> is not a valid representation or fails domain validation.</exception>");
        sb.AppendLine($"public static {info.TypeName} Parse(string s) => Parse(s, null);");
        sb.AppendLine($"/// <summary>Parses a string representation into a validated <see cref=\"{info.TypeName}\"/> using the specified format provider.</summary>");
        sb.AppendLine("/// <param name=\"s\">The string representation of the numeric value.</param>");
        sb.AppendLine("/// <param name=\"provider\">An object that supplies culture-specific formatting information, or <see langword=\"null\"/>.</param>");
        sb.AppendLine($"/// <returns>A validated <see cref=\"{info.TypeName}\"/> parsed from <paramref name=\"s\"/>.</returns>");
        sb.AppendLine("/// <exception cref=\"global::System.FormatException\"><paramref name=\"s\"/> is not a valid representation or fails domain validation.</exception>");
        sb.AppendLine($"public static {info.TypeName} Parse(string s, global::System.IFormatProvider? provider)");
        sb.OpenBrace();
        sb.AppendLine("if (TryParse(s, provider, out var result)) return result;");
        sb.AppendLine($"throw new global::System.FormatException(\"The input value is not valid for {info.TypeName}.\");");
        sb.CloseBrace();
        sb.AppendLine();

        sb.AppendLine($"/// <summary>Attempts to parse a string representation into a validated <see cref=\"{info.TypeName}\"/>.</summary>");
        sb.AppendLine("/// <param name=\"s\">The string representation to parse, or <see langword=\"null\"/>.</param>");
        sb.AppendLine("/// <param name=\"provider\">An object that supplies culture-specific formatting information, or <see langword=\"null\"/>.</param>");
        sb.AppendLine($"/// <param name=\"result\">When this method returns <see langword=\"true\"/>, contains the parsed <see cref=\"{info.TypeName}\"/>; otherwise, <see langword=\"default\"/>.</param>");
        sb.AppendLine("/// <returns><see langword=\"true\"/> if <paramref name=\"s\"/> was parsed and validated successfully; otherwise, <see langword=\"false\"/>.</returns>");
        sb.AppendLine($"public static bool TryParse([global::System.Diagnostics.CodeAnalysis.NotNullWhen(true)] string? s, global::System.IFormatProvider? provider, out {info.TypeName} result)");
        sb.OpenBrace();
        sb.AppendLine($"if ({info.BackingTypeName}.TryParse(s, provider, out var parsed))");
        sb.OpenBrace();
        sb.AppendLine($"if (TryCreate(parsed, out result, out _)) return true;");

        sb.CloseBrace();
        sb.AppendLine("result = default;");
        sb.AppendLine("return false;");
        sb.CloseBrace();
        sb.AppendLine();

        sb.AppendLine($"/// <summary>Parses a character span into a validated <see cref=\"{info.TypeName}\"/>.</summary>");
        sb.AppendLine("/// <param name=\"s\">The character span containing the numeric value.</param>");
        sb.AppendLine("/// <param name=\"provider\">An object that supplies culture-specific formatting information, or <see langword=\"null\"/>.</param>");
        sb.AppendLine($"/// <returns>A validated <see cref=\"{info.TypeName}\"/> parsed from <paramref name=\"s\"/>.</returns>");
        sb.AppendLine("/// <exception cref=\"global::System.FormatException\"><paramref name=\"s\"/> is not a valid representation or fails domain validation.</exception>");
        sb.AppendLine($"public static {info.TypeName} Parse(global::System.ReadOnlySpan<char> s, global::System.IFormatProvider? provider)");
        sb.OpenBrace();
        sb.AppendLine("if (TryParse(s, provider, out var result)) return result;");
        sb.AppendLine($"throw new global::System.FormatException(\"The span value is not valid.\");");
        sb.CloseBrace();
        sb.AppendLine();

        sb.AppendLine($"/// <summary>Attempts to parse a character span into a validated <see cref=\"{info.TypeName}\"/>.</summary>");
        sb.AppendLine("/// <param name=\"s\">The character span containing the numeric value.</param>");
        sb.AppendLine("/// <param name=\"provider\">An object that supplies culture-specific formatting information, or <see langword=\"null\"/>.</param>");
        sb.AppendLine($"/// <param name=\"result\">When this method returns <see langword=\"true\"/>, contains the parsed <see cref=\"{info.TypeName}\"/>; otherwise, <see langword=\"default\"/>.</param>");
        sb.AppendLine("/// <returns><see langword=\"true\"/> if <paramref name=\"s\"/> was parsed and validated successfully; otherwise, <see langword=\"false\"/>.</returns>");
        sb.AppendLine($"public static bool TryParse(global::System.ReadOnlySpan<char> s, global::System.IFormatProvider? provider, out {info.TypeName} result)");
        sb.OpenBrace();
        sb.AppendLine($"if ({info.BackingTypeName}.TryParse(s, provider, out var parsed))");
        sb.OpenBrace();
        sb.AppendLine($"if (TryCreate(parsed, out result, out _)) return true;");

        sb.CloseBrace();
        sb.AppendLine("result = default;");
        sb.AppendLine("return false;");
        sb.CloseBrace();
        sb.AppendLine();

        sb.AppendLine("#if NET8_0_OR_GREATER");
        sb.AppendLine($"/// <summary>Parses a UTF-8 byte span into a validated <see cref=\"{info.TypeName}\"/>.</summary>");
        sb.AppendLine("/// <param name=\"utf8Text\">The UTF-8 encoded character span containing the numeric value.</param>");
        sb.AppendLine("/// <param name=\"provider\">An object that supplies culture-specific formatting information, or <see langword=\"null\"/>.</param>");
        sb.AppendLine($"/// <returns>A validated <see cref=\"{info.TypeName}\"/> parsed from <paramref name=\"utf8Text\"/>.</returns>");
        sb.AppendLine("/// <exception cref=\"global::System.FormatException\"><paramref name=\"utf8Text\"/> is not a valid representation or fails domain validation.</exception>");
        sb.AppendLine($"public static {info.TypeName} Parse(global::System.ReadOnlySpan<byte> utf8Text, global::System.IFormatProvider? provider = null)");
        sb.OpenBrace();
        sb.AppendLine($"if (TryParse(utf8Text, provider, out var result)) return result;");
        sb.AppendLine($"throw new global::System.FormatException(\"The UTF-8 span value is not valid.\");");
        sb.CloseBrace();
        sb.AppendLine();

        sb.AppendLine($"/// <summary>Attempts to parse a UTF-8 byte span into a validated <see cref=\"{info.TypeName}\"/>.</summary>");
        sb.AppendLine("/// <param name=\"utf8Text\">The UTF-8 encoded character span containing the numeric value.</param>");
        sb.AppendLine("/// <param name=\"provider\">An object that supplies culture-specific formatting information, or <see langword=\"null\"/>.</param>");
        sb.AppendLine($"/// <param name=\"result\">When this method returns <see langword=\"true\"/>, contains the parsed <see cref=\"{info.TypeName}\"/>; otherwise, <see langword=\"default\"/>.</param>");
        sb.AppendLine("/// <returns><see langword=\"true\"/> if <paramref name=\"utf8Text\"/> was parsed and validated successfully; otherwise, <see langword=\"false\"/>.</returns>");
        sb.AppendLine($"public static bool TryParse(global::System.ReadOnlySpan<byte> utf8Text, global::System.IFormatProvider? provider, out {info.TypeName} result)");
        sb.OpenBrace();
        sb.AppendLine($"if ({info.BackingTypeName}.TryParse(utf8Text, provider, out var parsed))");
        sb.OpenBrace();
        sb.AppendLine($"if (TryCreate(parsed, out result, out _)) return true;");

        sb.CloseBrace();
        sb.AppendLine("result = default;");
        sb.AppendLine("return false;");
        sb.CloseBrace();
        sb.AppendLine("#endif");
        sb.AppendLine();
    }

    private static void GenerateFormatting(SourceBuilder sb, NumericPrimitiveTypeInfo info)
    {
        sb.AppendLine("// ─── Formatting ──────────────────────────────────────────────────");
        sb.AppendLine();

        sb.AppendLine("/// <summary>Deconstructs this instance into its underlying numeric value.</summary>");
        sb.AppendLine("/// <param name=\"value\">When this method returns, receives the underlying validated value.</param>");
        sb.AppendLine("/// <exception cref=\"global::System.InvalidOperationException\">The instance is the uninitialized <see langword=\"default\"/> value.</exception>");
        sb.AppendLine("public void Deconstruct(out " + info.BackingTypeName + " value) => value = Value;");
        sb.AppendLine();
        sb.AppendLine("/// <summary>Returns the string representation of the underlying value, or an empty string when <see cref=\"IsDefault\"/> is <see langword=\"true\"/>.</summary>");
        sb.AppendLine("/// <returns>The formatted numeric value, or <see cref=\"string.Empty\"/> for <see langword=\"default\"/> instances.</returns>");
        sb.AppendLine("public override string ToString() => IsDefault ? string.Empty : _value.ToString();");
        sb.AppendLine();

        sb.AppendLine("/// <summary>Formats the underlying value using the specified format string and format provider.</summary>");
        sb.AppendLine("/// <param name=\"format\">A standard or custom numeric format string, or <see langword=\"null\"/>.</param>");
        sb.AppendLine("/// <param name=\"formatProvider\">An object that supplies culture-specific formatting information, or <see langword=\"null\"/>.</param>");
        sb.AppendLine("/// <returns>The formatted numeric value, or <see cref=\"string.Empty\"/> when <see cref=\"IsDefault\"/> is <see langword=\"true\"/>.</returns>");
        sb.AppendLine("public string ToString(string? format, global::System.IFormatProvider? formatProvider)");
        sb.AppendLine("    => IsDefault ? string.Empty : _value.ToString(format, formatProvider);");
        sb.AppendLine();

        sb.AppendLine("/// <summary>Attempts to format the underlying value into the destination character span.</summary>");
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
        sb.AppendLine("/// <summary>Attempts to format the underlying value into the destination UTF-8 byte span.</summary>");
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

    private static void GenerateOperators(SourceBuilder sb, NumericPrimitiveTypeInfo info)
    {
        sb.AppendLine("// ─── Operators ────────────────────────────────────────────────────");
        sb.AppendLine();

        var cleanBacking = info.BackingTypeName.Replace("global::", "");
        var opExceptionType = !string.IsNullOrEmpty(info.CustomExceptionType)
            ? (info.CustomExceptionType!.StartsWith("global::", StringComparison.Ordinal) ? info.CustomExceptionType : $"global::{info.CustomExceptionType}")
            : "global::EricksonLopez.DomainPrimitives.DomainPrimitiveValidationException";
        sb.AppendLine($"/// <summary>Explicitly converts a <see cref=\"{info.TypeName}\"/> to its underlying <c>{cleanBacking}</c> value.</summary>");
        sb.AppendLine($"/// <param name=\"value\">The <see cref=\"{info.TypeName}\"/> instance to convert.</param>");
        sb.AppendLine($"/// <returns>The underlying validated <c>{cleanBacking}</c> value.</returns>");
        sb.AppendLine("/// <exception cref=\"global::System.InvalidOperationException\"><paramref name=\"value\"/> is the uninitialized <see langword=\"default\"/> value.</exception>");
        sb.AppendLine("[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]");
        sb.AppendLine($"public static explicit operator {info.BackingTypeName}({info.TypeName} value) =>");
        sb.AppendLine($"    value.IsDefault ? throw new global::System.InvalidOperationException(\"Cannot convert a default {info.TypeName} to {info.BackingTypeName}. Check IsDefault before casting.\") : value._value;");
        sb.AppendLine();

        sb.AppendLine($"/// <summary>Explicitly converts a raw <c>{cleanBacking}</c> to a <see cref=\"{info.TypeName}\"/>, enforcing all validation rules.</summary>");
        sb.AppendLine($"/// <param name=\"value\">The raw <c>{cleanBacking}</c> value to convert.</param>");
        sb.AppendLine($"/// <returns>A validated <see cref=\"{info.TypeName}\"/> wrapping <paramref name=\"value\"/>.</returns>");
        sb.AppendLine($"/// <exception cref=\"{opExceptionType}\"><paramref name=\"value\"/> fails domain validation rules.</exception>");
        sb.AppendLine($"public static explicit operator {info.TypeName}({info.BackingTypeName} value) => Create(value);");
        sb.AppendLine();

        if (info.AllowAddition)
        {
            sb.AppendLine($"/// <summary>Adds two <see cref=\"{info.TypeName}\"/> values and validates the resulting value.</summary>");
            sb.AppendLine($"/// <param name=\"left\">The first <see cref=\"{info.TypeName}\"/> operand.</param>");
            sb.AppendLine($"/// <param name=\"right\">The second <see cref=\"{info.TypeName}\"/> operand.</param>");
            sb.AppendLine($"/// <returns>A validated <see cref=\"{info.TypeName}\"/> representing the sum.</returns>");
            sb.AppendLine("/// <exception cref=\"global::System.InvalidOperationException\"><paramref name=\"left\"/> or <paramref name=\"right\"/> is <see langword=\"default\"/>.</exception>");
            sb.AppendLine($"/// <exception cref=\"{opExceptionType}\">The resulting sum fails domain validation rules.</exception>");
            sb.AppendLine($"public static {info.TypeName} operator +({info.TypeName} left, {info.TypeName} right) => Create(checked(({info.BackingTypeName})(left.Value + right.Value)));");
            sb.AppendLine();
        }

        if (info.AllowSubtraction)
        {
            sb.AppendLine($"/// <summary>Subtracts <paramref name=\"right\"/> from <paramref name=\"left\"/> and validates the resulting value.</summary>");
            sb.AppendLine($"/// <param name=\"left\">The minuend <see cref=\"{info.TypeName}\"/> operand.</param>");
            sb.AppendLine($"/// <param name=\"right\">The subtrahend <see cref=\"{info.TypeName}\"/> operand.</param>");
            sb.AppendLine($"/// <returns>A validated <see cref=\"{info.TypeName}\"/> representing the difference.</returns>");
            sb.AppendLine("/// <exception cref=\"global::System.InvalidOperationException\"><paramref name=\"left\"/> or <paramref name=\"right\"/> is <see langword=\"default\"/>.</exception>");
            sb.AppendLine($"/// <exception cref=\"{opExceptionType}\">The resulting difference fails domain validation rules.</exception>");
            sb.AppendLine($"public static {info.TypeName} operator -({info.TypeName} left, {info.TypeName} right) => Create(checked(({info.BackingTypeName})(left.Value - right.Value)));");
            sb.AppendLine();
        }

        if (info.AllowScalarMultiplication)
        {
            sb.AppendLine($"/// <summary>Multiplies a <see cref=\"{info.TypeName}\"/> by a scalar <c>{cleanBacking}</c> factor and validates the result.</summary>");
            sb.AppendLine($"/// <param name=\"left\">The <see cref=\"{info.TypeName}\"/> operand.</param>");
            sb.AppendLine($"/// <param name=\"right\">The scalar <c>{cleanBacking}</c> multiplier.</param>");
            sb.AppendLine($"/// <returns>A validated <see cref=\"{info.TypeName}\"/> representing the product.</returns>");
            sb.AppendLine("/// <exception cref=\"global::System.InvalidOperationException\"><paramref name=\"left\"/> is <see langword=\"default\"/>.</exception>");
            sb.AppendLine($"/// <exception cref=\"{opExceptionType}\">The resulting product fails domain validation rules.</exception>");
            sb.AppendLine($"public static {info.TypeName} operator *({info.TypeName} left, {info.BackingTypeName} right) => Create(checked(({info.BackingTypeName})(left.Value * right)));");
            sb.AppendLine($"/// <summary>Multiplies a scalar <c>{cleanBacking}</c> factor by a <see cref=\"{info.TypeName}\"/> and validates the result.</summary>");
            sb.AppendLine($"/// <param name=\"left\">The scalar <c>{cleanBacking}</c> multiplier.</param>");
            sb.AppendLine($"/// <param name=\"right\">The <see cref=\"{info.TypeName}\"/> operand.</param>");
            sb.AppendLine($"/// <returns>A validated <see cref=\"{info.TypeName}\"/> representing the product.</returns>");
            sb.AppendLine("/// <exception cref=\"global::System.InvalidOperationException\"><paramref name=\"right\"/> is <see langword=\"default\"/>.</exception>");
            sb.AppendLine($"/// <exception cref=\"{opExceptionType}\">The resulting product fails domain validation rules.</exception>");
            sb.AppendLine($"public static {info.TypeName} operator *({info.BackingTypeName} left, {info.TypeName} right) => Create(checked(({info.BackingTypeName})(left * right.Value)));");
            sb.AppendLine();
        }

        if (info.AllowScalarDivision)
        {
            sb.AppendLine($"/// <summary>Divides a <see cref=\"{info.TypeName}\"/> by a scalar <c>{cleanBacking}</c> divisor and validates the result.</summary>");
            sb.AppendLine($"/// <param name=\"left\">The dividend <see cref=\"{info.TypeName}\"/> operand.</param>");
            sb.AppendLine($"/// <param name=\"right\">The scalar <c>{cleanBacking}</c> divisor.</param>");
            sb.AppendLine($"/// <returns>A validated <see cref=\"{info.TypeName}\"/> representing the quotient.</returns>");
            sb.AppendLine("/// <exception cref=\"global::System.InvalidOperationException\"><paramref name=\"left\"/> is <see langword=\"default\"/>.</exception>");
            sb.AppendLine("/// <exception cref=\"global::System.DivideByZeroException\"><paramref name=\"right\"/> is zero.</exception>");
            sb.AppendLine($"/// <exception cref=\"{opExceptionType}\">The resulting quotient fails domain validation rules.</exception>");
            sb.AppendLine($"public static {info.TypeName} operator /({info.TypeName} left, {info.BackingTypeName} right) => Create(checked(({info.BackingTypeName})(left.Value / right)));");
            sb.AppendLine();
        }

        var isUnsigned = info.BackingTypeName is "byte" or "ushort" or "uint" or "ulong" or "nuint";
        if (info.AllowNegation && !isUnsigned)
        {
            var isSignedIntegral = info.BackingTypeName is "int" or "long" or "short" or "sbyte" or "nint";
            var negExpr = isSignedIntegral ? $"checked(({info.BackingTypeName})(-value.Value))" : $"({info.BackingTypeName})(-value.Value)";
            sb.AppendLine($"/// <summary>Negates a <see cref=\"{info.TypeName}\"/> value and validates the result.</summary>");
            sb.AppendLine($"/// <param name=\"value\">The <see cref=\"{info.TypeName}\"/> operand to negate.</param>");
            sb.AppendLine($"/// <returns>A validated <see cref=\"{info.TypeName}\"/> representing the negated value.</returns>");
            sb.AppendLine("/// <exception cref=\"global::System.InvalidOperationException\"><paramref name=\"value\"/> is <see langword=\"default\"/>.</exception>");
            sb.AppendLine($"/// <exception cref=\"{opExceptionType}\">The negated value fails domain validation rules.</exception>");
            sb.AppendLine($"public static {info.TypeName} operator -({info.TypeName} value) => Create({negExpr});");
            sb.AppendLine();
        }
    }

    private static string FormatInvariantDouble(double val)
    {
        if (double.IsNegativeInfinity(val)) return "double.NegativeInfinity";
        if (double.IsPositiveInfinity(val)) return "double.PositiveInfinity";
        if (val == double.MinValue) return "double.MinValue";
        if (val == double.MaxValue) return "double.MaxValue";
        return val.ToString("G17", System.Globalization.CultureInfo.InvariantCulture);
    }

    private static string? SanitizeNumericLiteral(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var trimmed = raw!.Trim();
        if (decimal.TryParse(trimmed, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var dec))
            return dec.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (long.TryParse(trimmed, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var lng))
            return lng.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (ulong.TryParse(trimmed, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var ulng))
            return ulng.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (double.TryParse(trimmed, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var dbl) && !double.IsNaN(dbl) && !double.IsInfinity(dbl))
            return dbl.ToString("G17", System.Globalization.CultureInfo.InvariantCulture);
        return null;
    }

    private static string FormatStringBoundLiteral(string sanitized, string backingType) => backingType switch
    {
        "decimal" => $"{sanitized}m",
        "float" => $"{sanitized}f",
        "long" => sanitized == "-9223372036854775808" ? "long.MinValue" : $"{sanitized}L",
        "ulong" => $"{sanitized}UL",
        "uint" => $"{sanitized}U",
        _ => $"({backingType}){sanitized}"
    };
}








