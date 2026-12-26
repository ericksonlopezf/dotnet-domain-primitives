// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using EricksonLopez.DomainPrimitives.Internal;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace EricksonLopez.DomainPrimitives.Analyzers;

/// <summary>
/// Validates attribute configurations on domain primitive types and assembly defaults, detecting invalid
/// or unsafe regex patterns (<c>DP0004</c>), conflicting normalization attributes (<c>DP0005</c>),
/// illegal constraint bounds (<c>DP0006</c>), and invalid custom exception types (<c>DP0017</c>).
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class AttributeValidationAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(
            DiagnosticDescriptors.DP0004_InvalidRegex,
            DiagnosticDescriptors.DP0005_ConflictingNormalization,
            DiagnosticDescriptors.DP0006_InvalidConstraintBounds,
            DiagnosticDescriptors.DP0017_InvalidExceptionType);

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterSyntaxNodeAction(AnalyzeAttributes, SyntaxKind.StructDeclaration, SyntaxKind.RecordStructDeclaration);
        context.RegisterCompilationAction(AnalyzeCompilation);
    }

    private static void AnalyzeAttributes(SyntaxNodeAnalysisContext context)
    {
        var typeDecl = (TypeDeclarationSyntax)context.Node;
        if (context.SemanticModel.GetDeclaredSymbol(typeDecl, context.CancellationToken) is not INamedTypeSymbol symbol)
            return;

        var attributes = symbol.GetAttributes();
        bool hasLowerCase = false;
        bool hasUpperCase = false;

        int? minLength = null;
        int? maxLength = null;
        AttributeData? lengthAttrToReport = null;

        foreach (var attr in attributes)
        {
            var name = attr.AttributeClass?.Name;

            // DP0005: Conflicting Normalizations (including implicit casing from shortcuts)
            if (name == "LowerCaseAttribute") hasLowerCase = true;
            if (name == "UpperCaseAttribute") hasUpperCase = true;
            if (GeneratorSharedCatalog.TryGetShortcutMetadata(name, out var shortcutMeta))
            {
                if (shortcutMeta.ForcesLowerCase) hasLowerCase = true;
                if (shortcutMeta.ForcesUpperCase) hasUpperCase = true;
            }

            // DP0004: Invalid or NonBacktracking-incompatible Regex
            if (name == "RegexAttribute" &&
                attr.ConstructorArguments.Length > 0 &&
                attr.ConstructorArguments[0].Value is string pattern)
            {
                try
                {
                    const RegexOptions nonBacktrackingFlag = (RegexOptions)1024;
                    var options = Enum.IsDefined(typeof(RegexOptions), nonBacktrackingFlag)
                        ? RegexOptions.CultureInvariant | nonBacktrackingFlag
                        : RegexOptions.CultureInvariant;
                    _ = new Regex(pattern, options);
                }
                catch (Exception ex) when (ex is ArgumentException or NotSupportedException)
                {
                    var syntax = attr.ApplicationSyntaxReference?.GetSyntax(context.CancellationToken);
                    if (syntax != null)
                    {
                        context.ReportDiagnostic(Diagnostic.Create(
                            DiagnosticDescriptors.DP0004_InvalidRegex,
                            syntax.GetLocation(),
                            pattern,
                            ex.Message));
                    }
                }
            }

            // DP0006: Invalid Constraint Bounds
            if (name == "MinLengthAttribute" &&
                attr.ConstructorArguments.Length > 0 &&
                attr.ConstructorArguments[0].Value is int minVal)
            {
                if (minVal < 0)
                {
                    ReportBoundsError(context, attr, minVal.ToString(CultureInfo.InvariantCulture), "0");
                }
                else
                {
                    minLength = minVal;
                    lengthAttrToReport ??= attr;
                }
            }
            else if (name == "MaxLengthAttribute" &&
                     attr.ConstructorArguments.Length > 0 &&
                     attr.ConstructorArguments[0].Value is int maxVal)
            {
                if (maxVal < 0)
                {
                    ReportBoundsError(context, attr, "0", maxVal.ToString(CultureInfo.InvariantCulture));
                }
                else
                {
                    maxLength = maxVal;
                    lengthAttrToReport ??= attr;
                }
            }
            else if (name == "ExactLengthAttribute" &&
                     attr.ConstructorArguments.Length > 0 &&
                     attr.ConstructorArguments[0].Value is int exactVal &&
                     exactVal < 0)
            {
                ReportBoundsError(context, attr, "0", exactVal.ToString(CultureInfo.InvariantCulture));
            }
            else if (name == "LengthAttribute")
            {
                if (attr.ConstructorArguments.Length >= 2 &&
                    attr.ConstructorArguments[0].Value is int lenMin &&
                    attr.ConstructorArguments[1].Value is int lenMax &&
                    (lenMin > lenMax || lenMin < 0))
                {
                    ReportBoundsError(context, attr, lenMin.ToString(CultureInfo.InvariantCulture), lenMax.ToString(CultureInfo.InvariantCulture));
                }
            }
            else if (name is "RangeAttribute" or "PrimitiveRangeAttribute")
            {
                if (attr.ConstructorArguments.Length >= 2)
                {
                    var minArg = attr.ConstructorArguments[0].Value;
                    var maxArg = attr.ConstructorArguments[1].Value;
                    bool minExclusive = attr.NamedArguments.Any(n => n.Key == "MinExclusive" && n.Value.Value is true);
                    bool maxExclusive = attr.NamedArguments.Any(n => n.Key == "MaxExclusive" && n.Value.Value is true);

                    if (minArg is double minD && maxArg is double maxD)
                    {
                        if (double.IsNaN(minD) || double.IsNaN(maxD) || minD > maxD || (minD == maxD && (minExclusive || maxExclusive)))
                        {
                            ReportBoundsError(context, attr, minD.ToString(CultureInfo.InvariantCulture), maxD.ToString(CultureInfo.InvariantCulture));
                        }
                    }
                    else if (minArg is int minI && maxArg is int maxI)
                    {
                        if (minI > maxI || (minI == maxI && (minExclusive || maxExclusive)))
                        {
                            ReportBoundsError(context, attr, minI.ToString(CultureInfo.InvariantCulture), maxI.ToString(CultureInfo.InvariantCulture));
                        }
                    }
                    else if (minArg is long minL && maxArg is long maxL)
                    {
                        if (minL > maxL || (minL == maxL && (minExclusive || maxExclusive)))
                        {
                            ReportBoundsError(context, attr, minL.ToString(CultureInfo.InvariantCulture), maxL.ToString(CultureInfo.InvariantCulture));
                        }
                    }
                    else if (minArg is string minS && maxArg is string maxS &&
                             decimal.TryParse(minS, NumberStyles.Any, CultureInfo.InvariantCulture, out var minDec) &&
                             decimal.TryParse(maxS, NumberStyles.Any, CultureInfo.InvariantCulture, out var maxDec) &&
                             (minDec > maxDec || (minDec == maxDec && (minExclusive || maxExclusive))))
                    {
                        ReportBoundsError(context, attr, minS, maxS);
                    }
                }
            }
        }

        if (minLength.HasValue && maxLength.HasValue && minLength.Value > maxLength.Value && lengthAttrToReport != null)
        {
            ReportBoundsError(context, lengthAttrToReport, minLength.Value.ToString(CultureInfo.InvariantCulture), maxLength.Value.ToString(CultureInfo.InvariantCulture));
        }

        if (hasLowerCase && hasUpperCase)
        {
            context.ReportDiagnostic(Diagnostic.Create(
                DiagnosticDescriptors.DP0005_ConflictingNormalization,
                typeDecl.Identifier.GetLocation(),
                symbol.Name));
        }
    }

    private static void ReportBoundsError(SyntaxNodeAnalysisContext context, AttributeData attr, string min, string max)
    {
        var syntax = attr.ApplicationSyntaxReference?.GetSyntax(context.CancellationToken);
        if (syntax != null)
        {
            context.ReportDiagnostic(Diagnostic.Create(
                DiagnosticDescriptors.DP0006_InvalidConstraintBounds,
                syntax.GetLocation(),
                min, max));
        }
    }

    private static void AnalyzeCompilation(CompilationAnalysisContext context)
    {
        foreach (var attr in context.Compilation.Assembly.GetAttributes())
        {
            if (attr.AttributeClass is { Name: "DomainPrimitivesDefaultsAttribute" } attrClass &&
                GeneratorSharedCatalog.IsEricksonLopezDomainPrimitiveNamespace(attrClass.ContainingNamespace))
            {
                foreach (var named in attr.NamedArguments)
                {
                    if (named.Key == "ExceptionType" && named.Value.Value is INamedTypeSymbol excType)
                    {
                        var exceptionTypeSymbol = context.Compilation.GetTypeByMetadataName("System.Exception");
                        bool inheritsFromException = false;
                        for (var current = excType.BaseType; current is not null && !inheritsFromException; current = current.BaseType)
                        {
                            if (SymbolEqualityComparer.Default.Equals(current, exceptionTypeSymbol))
                            {
                                inheritsFromException = true;
                            }
                        }

                        bool hasStringConstructor = !excType.IsAbstract && excType.Constructors.Any(ctor =>
                            ctor.DeclaredAccessibility == Accessibility.Public &&
                            ctor.Parameters.Length == 1 &&
                            ctor.Parameters[0].Type.SpecialType == SpecialType.System_String);

                        if (!inheritsFromException || !hasStringConstructor)
                        {
                            var syntax = attr.ApplicationSyntaxReference?.GetSyntax(context.CancellationToken);
                            context.ReportDiagnostic(Diagnostic.Create(
                                DiagnosticDescriptors.DP0017_InvalidExceptionType,
                                syntax?.GetLocation() ?? Location.None,
                                excType.Name));
                        }
                    }
                }
            }
        }
    }
}
