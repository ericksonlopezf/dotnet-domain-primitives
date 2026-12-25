// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Linq;
using EricksonLopez.DomainPrimitives.Internal;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace EricksonLopez.DomainPrimitives.Analyzers;

/// <summary>
/// Detects domain primitive types that share identical attribute configurations within the
/// same compilation, indicating potential copy-paste duplication of domain concepts.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class DuplicatePrimitiveLogicAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.DP0013_PossibleDuplicatePrimitiveLogic);

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(compilationContext =>
        {
            var symbols = new ConcurrentBag<INamedTypeSymbol>();

            compilationContext.RegisterSymbolAction(symbolContext =>
            {
                var typeSymbol = (INamedTypeSymbol)symbolContext.Symbol;

                if (typeSymbol.TypeKind == TypeKind.Struct && typeSymbol.IsRecord)
                {
                    var attrs = typeSymbol.GetAttributes();
                    bool hasDomainAttr = false;
                    bool isStrongId = false;

                    foreach (var attr in attrs)
                    {
                        if (IsDomainPrimitiveAttribute(attr))
                        {
                            hasDomainAttr = true;
                            if (attr.AttributeClass?.Name == "StrongIdAttribute")
                                isStrongId = true;
                        }
                    }

                    // StrongId<T> types represent distinct entity identities by design (CustomerId vs OrderId).
                    if (hasDomainAttr && !isStrongId)
                    {
                        symbols.Add(typeSymbol);
                    }
                }
            }, SymbolKind.NamedType);

            compilationContext.RegisterCompilationEndAction(endContext =>
            {
                var grouped = symbols
                    .OrderBy(static s => s.Name, StringComparer.Ordinal)
                    .ThenBy(static s => s.ToDisplayString(), StringComparer.Ordinal)
                    .GroupBy(GetAttributeSignature, StringComparer.Ordinal)
                    .Where(static g => !string.IsNullOrEmpty(g.Key));

                foreach (var group in grouped)
                {
                    var symbolList = group.ToList();
                    if (symbolList.Count < 2)
                        continue;

                    var primary = symbolList[0];
                    for (int j = 1; j < symbolList.Count; j++)
                    {
                        var duplicate = symbolList[j];
                        foreach (var location in duplicate.Locations)
                        {
                            if (location.IsInSource && !PublicConstructorBypassAnalyzer.IsInGeneratedCode(location))
                            {
                                endContext.ReportDiagnostic(Diagnostic.Create(
                                    DiagnosticDescriptors.DP0013_PossibleDuplicatePrimitiveLogic,
                                    location,
                                    duplicate.Name,
                                    primary.Name));
                            }
                        }
                    }
                }
            });
        });
    }

    internal static bool IsShortcutAttribute(string? name) =>
        GeneratorSharedCatalog.TryGetShortcutMetadata(name, out _);

    internal static bool IsDomainPrimitiveAttribute(AttributeData a) =>
        GeneratorSharedCatalog.IsEricksonLopezDomainPrimitiveNamespace(a.AttributeClass?.ContainingNamespace);

    internal static string GetAttributeSignature(INamedTypeSymbol symbol)
    {
        var domainAttrs = symbol.GetAttributes()
            .Where(IsDomainPrimitiveAttribute)
            .OrderBy(static a => a.AttributeClass?.Name, StringComparer.Ordinal)
            .ToList();

        if (domainAttrs.Count == 0)
            return string.Empty;

        bool isValueObject = false;
        bool isSmartEnum = false;

        var parts = domainAttrs.Select(a =>
        {
            var ac = a.AttributeClass;
            if (ac?.Name == "ValueObjectAttribute") isValueObject = true;
            if (ac?.Name == "SmartEnumAttribute") isSmartEnum = true;

            var typeArgs = ac is { IsGenericType: true, TypeArguments.Length: > 0 }
                ? "<" + string.Join(",", ac.TypeArguments.Select(static t => t.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat))) + ">"
                : string.Empty;
            var args = string.Join(",", a.ConstructorArguments.Select(FormatTypedConstant));
            var namedArgs = string.Join(",", a.NamedArguments.OrderBy(static n => n.Key, StringComparer.Ordinal).Select(n => $"{n.Key}={FormatTypedConstant(n.Value)}"));
            return $"{ac?.Name}{typeArgs}({args}){{{namedArgs}}}";
        }).ToList();

        if (isValueObject)
        {
            var props = symbol.GetMembers()
                .OfType<IPropertySymbol>()
                .Where(static p => !p.IsStatic && !p.IsImplicitlyDeclared && p.DeclaredAccessibility == Accessibility.Public)
                .OrderBy(static p => p.Name, StringComparer.Ordinal)
                .Select(static p => $"{p.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)}:{p.Name}");
            parts.Add("VOProps[" + string.Join(",", props) + "]");
        }

        if (isSmartEnum)
        {
            var members = symbol.GetMembers()
                .Where(m => m.IsStatic && !m.IsImplicitlyDeclared && m.DeclaredAccessibility == Accessibility.Public &&
                            ((m is IFieldSymbol fs && SymbolEqualityComparer.Default.Equals(fs.Type, symbol)) ||
                             (m is IPropertySymbol ps && SymbolEqualityComparer.Default.Equals(ps.Type, symbol))))
                .OrderBy(static m => m.Name, StringComparer.Ordinal)
                .Select(static m => m.Name);
            parts.Add("EnumMembers[" + string.Join(",", members) + "]");
        }

        return string.Join("|", parts);
    }

    internal static string FormatTypedConstant(TypedConstant constant)
    {
        if (constant.IsNull)
            return "null";

        if (constant.Kind == TypedConstantKind.Array)
        {
            return "[" + string.Join(",", constant.Values.Select(FormatTypedConstant)) + "]";
        }

        if (constant.Kind == TypedConstantKind.Type && constant.Value is ITypeSymbol typeVal)
        {
            return typeVal.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        }

        return Convert.ToString(constant.Value, System.Globalization.CultureInfo.InvariantCulture) ?? "null";
    }
}
