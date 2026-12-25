// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace EricksonLopez.DomainPrimitives.Analyzers;

/// <summary>
/// Detects when a domain primitive type declares a public constructor that can bypass
/// the source-generated validation pipeline.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PublicConstructorBypassAnalyzer : DiagnosticAnalyzer
{
    internal static readonly string[] DomainPrimitiveAttributeNames =
    [
        "StrongIdAttribute", "StringPrimitiveAttribute", "NumericPrimitiveAttribute",
        "DatePrimitiveAttribute", "SmartEnumAttribute", "ValueObjectAttribute",
        "EmailAttribute", "PhoneAttribute", "UrlAttribute", "SlugAttribute",
        "CountryCodeAttribute", "LanguageCodeAttribute", "CurrencyCodeAttribute",
        "UsernameAttribute", "PasswordHashAttribute", "HexColorAttribute",
        "IPAddressAttribute", "MacAddressAttribute", "IBANAttribute", "ISBNAttribute", "VINAttribute",
        "MoneyAttribute", "PercentageAttribute", "LatitudeAttribute", "LongitudeAttribute",
        "AgeAttribute", "WeightAttribute", "HeightAttribute", "DistanceAttribute",
        "TemperatureAttribute", "ScoreAttribute", "QuantityAttribute", "PriceAttribute",
        "TaxRateAttribute", "DiscountAttribute", "RatingAttribute",
        "BirthDateAttribute", "ExpirationDateAttribute", "BusinessDateAttribute",
        "FiscalYearAttribute", "MonthAttribute", "QuarterAttribute", "WeekAttribute",
        "DateRangeAttribute", "TimeRangeAttribute"
    ];

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.DP0012_PublicConstructorBypass);

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterSymbolAction(AnalyzeNamedType, SymbolKind.NamedType);
    }

    internal static void AnalyzeNamedType(SymbolAnalysisContext context)
    {
        var typeSymbol = (INamedTypeSymbol)context.Symbol;

        if (!typeSymbol.IsValueType || !typeSymbol.IsRecord) return;

        var hasDomainPrimitiveAttribute = typeSymbol.GetAttributes().Any(static attr =>
            attr.AttributeClass != null &&
            DomainPrimitiveAttributeNames.Contains(attr.AttributeClass.Name));

        if (!hasDomainPrimitiveAttribute) return;

        foreach (var constructor in typeSymbol.Constructors)
        {
            if (constructor.DeclaredAccessibility != Accessibility.Public || constructor.IsImplicitlyDeclared)
                continue;

            foreach (var location in constructor.Locations)
            {
                if (location.IsInSource && !IsInGeneratedCode(location))
                {
                    context.ReportDiagnostic(Diagnostic.Create(
                        DiagnosticDescriptors.DP0012_PublicConstructorBypass,
                        location,
                        typeSymbol.Name));
                }
            }
        }
    }

    internal static bool IsInGeneratedCode(Location location)
    {
        var filePath = location.SourceTree?.FilePath;
        return filePath != null && (filePath.EndsWith(".g.cs", StringComparison.OrdinalIgnoreCase) || filePath.EndsWith(".generated.cs", StringComparison.OrdinalIgnoreCase));
    }
}
