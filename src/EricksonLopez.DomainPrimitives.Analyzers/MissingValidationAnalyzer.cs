// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Immutable;
using System.Linq;
using EricksonLopez.DomainPrimitives.Internal;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace EricksonLopez.DomainPrimitives.Analyzers;

/// <summary>
/// Detects domain primitive types that declare no validation rules, ensuring that
/// every primitive enforces at least one invariant to justify its existence.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class MissingValidationAnalyzer : DiagnosticAnalyzer
{
    internal static readonly string[] ValidationAttributeNames =
    [
        "MinLengthAttribute", "MaxLengthAttribute", "LengthAttribute", "ExactLengthAttribute",
        "RegexAttribute", "RangeAttribute", "PrimitiveRangeAttribute", "NotEmptyAttribute", "CustomValidatorAttribute"
    ];

    internal static readonly string[] DomainShortcutAttributeNames =
    [
        "EmailAttribute", "PhoneAttribute", "UrlAttribute", "SlugAttribute",
        "CountryCodeAttribute", "LanguageCodeAttribute", "CurrencyCodeAttribute",
        "UsernameAttribute", "PasswordHashAttribute", "HexColorAttribute",
        "IPAddressAttribute", "MacAddressAttribute", "IBANAttribute", "ISBNAttribute", "VINAttribute",
        "LatitudeAttribute", "LongitudeAttribute", "AgeAttribute", "WeightAttribute", "HeightAttribute",
        "DistanceAttribute", "TemperatureAttribute", "ScoreAttribute", "QuantityAttribute",
        "PriceAttribute", "TaxRateAttribute", "DiscountAttribute", "RatingAttribute",
        "PercentageAttribute", "MoneyAttribute", "BirthDateAttribute", "ExpirationDateAttribute",
        "BusinessDateAttribute", "FiscalYearAttribute", "MonthAttribute", "QuarterAttribute",
        "WeekAttribute", "DateRangeAttribute", "TimeRangeAttribute"
    ];

    internal static readonly string[] StringIdConstraintAttributeNames =
    [
        "MinLengthAttribute", "MaxLengthAttribute", "LengthAttribute", "ExactLengthAttribute", "RegexAttribute", "CustomValidatorAttribute"
    ];

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.DP0009_MissingValidation);

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeStructDeclaration, SyntaxKind.StructDeclaration, SyntaxKind.RecordStructDeclaration);
    }

    private static void AnalyzeStructDeclaration(SyntaxNodeAnalysisContext context)
    {
        var typeDeclaration = (TypeDeclarationSyntax)context.Node;
        if (context.SemanticModel.GetDeclaredSymbol(typeDeclaration, context.CancellationToken) is not INamedTypeSymbol symbol)
            return;

        bool isPrimitive = false;
        bool isStringPrimitive = false;
        bool hasValidation = false;
        bool hasShortcut = false;
        bool isStringBackedStrongId = false;
        bool hasStringIdConstraint = false;

        foreach (var attr in symbol.GetAttributes())
        {
            var attrClass = attr.AttributeClass;
            if (attrClass is null || !GeneratorSharedCatalog.IsEricksonLopezDomainPrimitiveNamespace(attrClass.ContainingNamespace))
                continue;

            var name = attrClass.Name;

            if (name is "StringPrimitiveAttribute" or "NumericPrimitiveAttribute" or "DatePrimitiveAttribute")
            {
                isPrimitive = true;
                if (name == "StringPrimitiveAttribute")
                    isStringPrimitive = true;

                if (attr.NamedArguments.Any(static arg => (arg.Key == "PastOnly" || arg.Key == "FutureOnly") && arg.Value.Value is true))
                {
                    hasValidation = true;
                }
            }

            if (name == "StrongIdAttribute" && attrClass.TypeArguments.Length == 1)
            {
                var backingType = attrClass.TypeArguments[0];
                if (backingType.SpecialType == SpecialType.System_String)
                {
                    isStringBackedStrongId = true;
                }
            }

            if (ValidationAttributeNames.Contains(name))
            {
                hasValidation = true;
            }

            if (StringIdConstraintAttributeNames.Contains(name))
            {
                hasStringIdConstraint = true;
            }

            if (DomainShortcutAttributeNames.Contains(name))
            {
                hasShortcut = true;
            }
        }

        // Honor assembly-level [assembly: DomainPrimitivesDefaults(NotEmpty = true / MaxLength = ...)] for StringPrimitive
        if (isStringPrimitive && !hasValidation)
        {
            foreach (var asmAttr in context.Compilation.Assembly.GetAttributes())
            {
                if (asmAttr.AttributeClass is { Name: "DomainPrimitivesDefaultsAttribute" } ac &&
                    GeneratorSharedCatalog.IsEricksonLopezDomainPrimitiveNamespace(ac.ContainingNamespace))
                {
                    foreach (var named in asmAttr.NamedArguments)
                    {
                        if (named.Key == "NotEmpty" && named.Value.Value is true)
                            hasValidation = true;
                        else if (named.Key == "MaxLength" && named.Value.Value is int ml && ml > 0)
                            hasValidation = true;
                    }
                }
            }
        }

        if (isPrimitive && !hasValidation && !hasShortcut)
        {
            context.ReportDiagnostic(Diagnostic.Create(
                DiagnosticDescriptors.DP0009_MissingValidation,
                typeDeclaration.Identifier.GetLocation(),
                symbol.Name));
        }

        if (isStringBackedStrongId && !hasStringIdConstraint)
        {
            context.ReportDiagnostic(Diagnostic.Create(
                DiagnosticDescriptors.DP0009_MissingValidation,
                typeDeclaration.Identifier.GetLocation(),
                $"{symbol.Name} (StrongId<string> without length or format constraints — add [MinLength], [MaxLength], or [Regex])"));
        }
    }
}
