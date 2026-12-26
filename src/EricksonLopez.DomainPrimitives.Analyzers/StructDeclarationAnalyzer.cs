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
/// Enforces structural declaration requirements on domain primitive types, ensuring that
/// every decorated type is declared as a <c>readonly partial record struct</c>.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class StructDeclarationAnalyzer : DiagnosticAnalyzer
{
    internal static readonly string[] TriggerAttributes =
    {
        "StrongId", "StringPrimitive", "NumericPrimitive", "DatePrimitive", "ValueObject", "SmartEnum",
        "Email", "Phone", "Url", "Slug", "CountryCode", "LanguageCode", "CurrencyCode", "Username",
        "PasswordHash", "HexColor", "IPAddress", "MacAddress", "IBAN", "ISBN", "VIN",
        "Money", "Percentage", "Latitude", "Longitude", "Age", "Weight", "Height", "Distance", "Temperature", "Score",
        "Quantity", "Price", "TaxRate", "Discount", "Rating",
        "BirthDate", "ExpirationDate", "BusinessDate", "FiscalYear", "Month", "Quarter", "Week", "DateRange", "TimeRange"
    };

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(
            DiagnosticDescriptors.DP0001_MustBePartial,
            DiagnosticDescriptors.DP0002_MustBeReadonly,
            DiagnosticDescriptors.DP0003_MustBeRecordStruct);

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterSyntaxNodeAction(
            AnalyzeStructDeclaration,
            SyntaxKind.StructDeclaration,
            SyntaxKind.RecordStructDeclaration,
            SyntaxKind.ClassDeclaration,
            SyntaxKind.RecordDeclaration);
    }

    internal void AnalyzeStructDeclaration(SyntaxNodeAnalysisContext context)
    {
        var typeDecl = (TypeDeclarationSyntax)context.Node;

        bool hasDomainAttribute = typeDecl.AttributeLists
            .SelectMany(static l => l.Attributes)
            .Any(attr => IsMatchingDomainAttribute(attr, context));

        if (!hasDomainAttribute) return;

        var typeName = typeDecl.Identifier.Text;

        // DP0003: Must be record struct
        if (!typeDecl.IsKind(SyntaxKind.RecordStructDeclaration))
        {
            context.ReportDiagnostic(Diagnostic.Create(
                DiagnosticDescriptors.DP0003_MustBeRecordStruct,
                typeDecl.Identifier.GetLocation(),
                typeName));
            return;
        }

        // DP0001: Must be partial
        if (!typeDecl.Modifiers.Any(SyntaxKind.PartialKeyword))
        {
            context.ReportDiagnostic(Diagnostic.Create(
                DiagnosticDescriptors.DP0001_MustBePartial,
                typeDecl.Identifier.GetLocation(),
                typeName));
        }

        // DP0002: Must be readonly
        if (!typeDecl.Modifiers.Any(SyntaxKind.ReadOnlyKeyword))
        {
            context.ReportDiagnostic(Diagnostic.Create(
                DiagnosticDescriptors.DP0002_MustBeReadonly,
                typeDecl.Identifier.GetLocation(),
                typeName));
        }
    }

    private static bool IsMatchingDomainAttribute(AttributeSyntax attr, SyntaxNodeAnalysisContext context)
    {
        var rawName = attr.Name switch
        {
            QualifiedNameSyntax q => q.Right.Identifier.Text,
            AliasQualifiedNameSyntax a => a.Name.Identifier.Text,
            SimpleNameSyntax s => s.Identifier.Text,
            _ => attr.Name.ToString()
        };

        var stripped = rawName.EndsWith("Attribute", StringComparison.Ordinal)
            ? rawName.Substring(0, rawName.Length - 9)
            : rawName;

        if (Array.IndexOf(TriggerAttributes, stripped) < 0)
            return false;

        // When semantic resolution finds a real attribute symbol (e.g. System.ComponentModel.DataAnnotations.PhoneAttribute),
        // verify that it belongs to EricksonLopez.DomainPrimitives to eliminate cross-library false positives.
        if (attr.SyntaxTree == context.SemanticModel.SyntaxTree)
        {
            var symbolInfo = context.SemanticModel.GetSymbolInfo(attr, context.CancellationToken);
            var attrType = (symbolInfo.Symbol as IMethodSymbol)?.ContainingType ?? symbolInfo.Symbol as INamedTypeSymbol;
            if (attrType is not null && attrType.TypeKind != TypeKind.Error)
            {
                return GeneratorSharedCatalog.IsEricksonLopezDomainPrimitiveNamespace(attrType.ContainingNamespace);
            }
        }

        return true;
    }
}
