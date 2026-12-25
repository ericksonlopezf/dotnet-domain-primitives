// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using EricksonLopez.DomainPrimitives.Internal;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace EricksonLopez.DomainPrimitives.Analyzers;

/// <summary>
/// Enforces API surface quality rules on domain primitive types, including
/// API budget limits, missing XML documentation, and invalid factory method names.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ApiReviewAnalyzer : DiagnosticAnalyzer
{
    internal static readonly ImmutableHashSet<string> PrimitiveAttributeNames = ImmutableHashSet.Create(
        "StringPrimitive", "StringPrimitiveAttribute",
        "NumericPrimitive", "NumericPrimitiveAttribute",
        "DatePrimitive", "DatePrimitiveAttribute",
        "StrongId", "StrongIdAttribute",
        "ValueObject", "ValueObjectAttribute",
        "SmartEnum", "SmartEnumAttribute"
    );

    internal static readonly ImmutableHashSet<string> ValidFactoryNames = ImmutableHashSet.Create(
        "Create", "TryCreate", "Parse", "TryParse",
        "Reconstitute", "FromValue", "TryFromValue", "FromName", "TryFromName"
    );

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(
        DiagnosticDescriptors.DP0014_ApiSurfaceBudgetExceeded,
        DiagnosticDescriptors.DP0015_MissingXmlDocumentation,
        DiagnosticDescriptors.DP0016_InvalidFactoryMethodName
    );

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterSymbolStartAction(symbolStart =>
        {
            var namedType = (INamedTypeSymbol)symbolStart.Symbol;

            string? primitiveCategory = ResolvePrimitiveCategory(namedType);
            if (primitiveCategory is null)
                return;

            symbolStart.RegisterSymbolEndAction(symbolEnd =>
            {
                AnalyzeSymbol((INamedTypeSymbol)symbolEnd.Symbol, primitiveCategory, symbolEnd);
            });
        }, SymbolKind.NamedType);
    }

    private static string? ResolvePrimitiveCategory(INamedTypeSymbol namedType)
    {
        foreach (var attr in namedType.GetAttributes())
        {
            var ac = attr.AttributeClass;
            if (ac is null) continue;

            if (PrimitiveAttributeNames.Contains(ac.Name) &&
                GeneratorSharedCatalog.IsEricksonLopezDomainPrimitiveNamespace(ac.ContainingNamespace))
            {
                return ac.Name.EndsWith("Attribute", StringComparison.Ordinal) ? ac.Name : ac.Name + "Attribute";
            }

            if (GeneratorSharedCatalog.IsEricksonLopezDomainPrimitiveNamespace(ac.ContainingNamespace) &&
                GeneratorSharedCatalog.TryGetShortcutMetadata(ac.Name, out var meta))
            {
                return meta.Category switch
                {
                    "Numeric" => "NumericPrimitiveAttribute",
                    "Date" => "DatePrimitiveAttribute",
                    _ => "StringPrimitiveAttribute"
                };
            }
        }
        return null;
    }

    private static void AnalyzeSymbol(INamedTypeSymbol namedTypeSymbol, string primitiveType, SymbolAnalysisContext context)
    {
        var publicMembers = namedTypeSymbol.GetMembers().Where(m =>
            m.DeclaredAccessibility == Accessibility.Public &&
            !m.IsImplicitlyDeclared &&
            !IsGeneratedMember(m) &&
            m.Kind is SymbolKind.Method or SymbolKind.Property or SymbolKind.Field &&
            !(m is IMethodSymbol ms && ms.MethodKind is MethodKind.PropertyGet or MethodKind.PropertySet or MethodKind.EventAdd or MethodKind.EventRemove)).ToList();

        int maxBudget = primitiveType switch
        {
            "NumericPrimitiveAttribute" => 27,
            "StrongIdAttribute" => 15,
            "DatePrimitiveAttribute" => 23,
            "ValueObjectAttribute" => 20 + publicMembers.Count(m => m.Kind is SymbolKind.Property or SymbolKind.Field),
            "SmartEnumAttribute" => 12 + publicMembers.Count(m => m.IsStatic && m.Kind is SymbolKind.Field or SymbolKind.Property),
            _ => 25
        };

        if (publicMembers.Count > maxBudget)
        {
            var diagnostic = Diagnostic.Create(DiagnosticDescriptors.DP0014_ApiSurfaceBudgetExceeded, namedTypeSymbol.Locations[0], namedTypeSymbol.Name, publicMembers.Count, maxBudget);
            context.ReportDiagnostic(diagnostic);
        }

        foreach (var member in publicMembers)
        {
            if (member is IMethodSymbol methodSymbol)
            {
                if (methodSymbol.MethodKind != MethodKind.Ordinary) continue;
                if (methodSymbol.IsOverride) continue;

                if (methodSymbol.IsStatic && SymbolEqualityComparer.Default.Equals(methodSymbol.ReturnType, namedTypeSymbol))
                {
                    if (!ValidFactoryNames.Contains(methodSymbol.Name))
                    {
                        var diagnostic = Diagnostic.Create(DiagnosticDescriptors.DP0016_InvalidFactoryMethodName, methodSymbol.Locations[0], methodSymbol.Name, namedTypeSymbol.Name);
                        context.ReportDiagnostic(diagnostic);
                    }
                }
            }

            if (member.DeclaringSyntaxReferences.Any())
            {
                if (!HasXmlDocumentation(member, context.CancellationToken))
                {
                    var diagnostic = Diagnostic.Create(DiagnosticDescriptors.DP0015_MissingXmlDocumentation, member.Locations[0], member.Name, namedTypeSymbol.Name);
                    context.ReportDiagnostic(diagnostic);
                }
            }
        }
    }

    internal static bool HasXmlDocumentation(ISymbol member, CancellationToken ct)
    {
        string? xmlDocs = member.GetDocumentationCommentXml(cancellationToken: ct);
        if (!string.IsNullOrWhiteSpace(xmlDocs))
            return true;

        // When DocumentationMode == DocumentationMode.None (e.g., GenerateDocumentationFile=false),
        // GetDocumentationCommentXml() returns empty even when /// trivia exists in source.
        foreach (var syntaxRef in member.DeclaringSyntaxReferences)
        {
            var syntax = syntaxRef.GetSyntax(ct);
            var targetSyntax = syntax.Parent is Microsoft.CodeAnalysis.CSharp.Syntax.VariableDeclarationSyntax varDecl &&
                               varDecl.Parent is Microsoft.CodeAnalysis.CSharp.Syntax.FieldDeclarationSyntax fieldDecl
                ? fieldDecl
                : syntax;

            foreach (var trivia in targetSyntax.GetLeadingTrivia())
            {
                if (trivia.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia) ||
                    trivia.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia))
                {
                    return true;
                }

                if (trivia.IsKind(SyntaxKind.SingleLineCommentTrivia) &&
                    trivia.ToString().StartsWith("///", StringComparison.Ordinal))
                {
                    return true;
                }
            }
        }

        return false;
    }

    internal static bool IsGeneratedMember(ISymbol symbol)
    {
        foreach (var location in symbol.Locations)
        {
            var filePath = location.SourceTree?.FilePath;
            if (filePath != null && (filePath.EndsWith(".g.cs", StringComparison.OrdinalIgnoreCase) || filePath.EndsWith(".generated.cs", StringComparison.OrdinalIgnoreCase)))
            {
                return true;
            }
        }
        return false;
    }
}
