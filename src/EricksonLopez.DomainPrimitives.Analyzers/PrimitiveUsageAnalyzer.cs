// Copyright © Erickson Lopez. MIT License.
using System.Collections.Immutable;
using System.Linq;
using EricksonLopez.DomainPrimitives.Internal;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace EricksonLopez.DomainPrimitives.Analyzers;

/// <summary>
/// Detects usage of the default constructor, <c>default</c> literal, or uninitialized array allocation
/// on domain primitive types, where the standard <c>Create()</c> factory should be used instead.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PrimitiveUsageAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.DP0007_AvoidDefaultConstructor);

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterSyntaxNodeAction(AnalyzeObjectCreation, SyntaxKind.ObjectCreationExpression);
        context.RegisterSyntaxNodeAction(AnalyzeImplicitObjectCreation, SyntaxKind.ImplicitObjectCreationExpression);
        context.RegisterSyntaxNodeAction(AnalyzeDefaultExpression, SyntaxKind.DefaultExpression);
        context.RegisterSyntaxNodeAction(AnalyzeDefaultLiteralExpression, SyntaxKind.DefaultLiteralExpression);
        context.RegisterSyntaxNodeAction(AnalyzeArrayCreation, SyntaxKind.ArrayCreationExpression);
    }

    private static void AnalyzeObjectCreation(SyntaxNodeAnalysisContext context)
    {
        var objectCreation = (ObjectCreationExpressionSyntax)context.Node;

        var symbolInfo = context.SemanticModel.GetSymbolInfo(objectCreation.Type, context.CancellationToken);
        if (symbolInfo.Symbol is not INamedTypeSymbol typeSymbol) return;
        if (!IsDomainPrimitive(typeSymbol)) return;

        bool hasArgs = objectCreation.ArgumentList is { Arguments.Count: > 0 };
        bool hasInitializer = objectCreation.Initializer is { Expressions.Count: > 0 };

        // Parameterless construction or external object-initializer bypass on [ValueObject] outside the type itself
        if (!hasArgs)
        {
            if (hasInitializer && IsInsideDeclaredType(objectCreation, typeSymbol, context))
                return;

            context.ReportDiagnostic(Diagnostic.Create(
                DiagnosticDescriptors.DP0007_AvoidDefaultConstructor,
                objectCreation.GetLocation(),
                typeSymbol.Name));
        }
    }

    private static void AnalyzeImplicitObjectCreation(SyntaxNodeAnalysisContext context)
    {
        var objectCreation = (ImplicitObjectCreationExpressionSyntax)context.Node;

        if (objectCreation.ArgumentList is { Arguments.Count: > 0 })
            return;

        var symbolInfo = context.SemanticModel.GetSymbolInfo(objectCreation, context.CancellationToken);
        if (symbolInfo.Symbol is IMethodSymbol { ContainingType: INamedTypeSymbol typeSymbol } &&
            IsDomainPrimitive(typeSymbol))
        {
            if (objectCreation.Initializer is { Expressions.Count: > 0 } &&
                IsInsideDeclaredType(objectCreation, typeSymbol, context))
            {
                return;
            }

            context.ReportDiagnostic(Diagnostic.Create(
                DiagnosticDescriptors.DP0007_AvoidDefaultConstructor,
                objectCreation.GetLocation(),
                typeSymbol.Name));
        }
    }

    private static void AnalyzeDefaultExpression(SyntaxNodeAnalysisContext context)
    {
        var defaultExpr = (DefaultExpressionSyntax)context.Node;

        var symbolInfo = context.SemanticModel.GetSymbolInfo(defaultExpr.Type, context.CancellationToken);
        if (symbolInfo.Symbol is not INamedTypeSymbol typeSymbol) return;

        if (IsDomainPrimitive(typeSymbol))
        {
            context.ReportDiagnostic(Diagnostic.Create(
                DiagnosticDescriptors.DP0007_AvoidDefaultConstructor,
                defaultExpr.GetLocation(),
                typeSymbol.Name));
        }
    }

    private static void AnalyzeDefaultLiteralExpression(SyntaxNodeAnalysisContext context)
    {
        var defaultLiteralExpr = (LiteralExpressionSyntax)context.Node;

        var typeInfo = context.SemanticModel.GetTypeInfo(defaultLiteralExpr, context.CancellationToken);
        if (typeInfo.Type is not INamedTypeSymbol typeSymbol) return;

        if (IsDomainPrimitive(typeSymbol))
        {
            context.ReportDiagnostic(Diagnostic.Create(
                DiagnosticDescriptors.DP0007_AvoidDefaultConstructor,
                defaultLiteralExpr.GetLocation(),
                typeSymbol.Name));
        }
    }

    private static void AnalyzeArrayCreation(SyntaxNodeAnalysisContext context)
    {
        var arrayCreation = (ArrayCreationExpressionSyntax)context.Node;
        if (arrayCreation.Initializer is not null)
            return;

        // Allow zero-length empty arrays: new CustomerId[0]
        if (arrayCreation.Type.RankSpecifiers.Count == 1 &&
            arrayCreation.Type.RankSpecifiers[0].Sizes.Count == 1 &&
            context.SemanticModel.GetConstantValue(arrayCreation.Type.RankSpecifiers[0].Sizes[0], context.CancellationToken) is { HasValue: true, Value: 0 })
        {
            return;
        }

        if (context.SemanticModel.GetTypeInfo(arrayCreation, context.CancellationToken).Type is IArrayTypeSymbol { ElementType: INamedTypeSymbol elementType } &&
            IsDomainPrimitive(elementType))
        {
            context.ReportDiagnostic(Diagnostic.Create(
                DiagnosticDescriptors.DP0007_AvoidDefaultConstructor,
                arrayCreation.GetLocation(),
                elementType.Name));
        }
    }

    private static bool IsInsideDeclaredType(SyntaxNode node, INamedTypeSymbol targetType, SyntaxNodeAnalysisContext context)
    {
        var enclosingTypeSyntax = node.FirstAncestorOrSelf<TypeDeclarationSyntax>();
        if (enclosingTypeSyntax is null) return false;
        var enclosingSymbol = context.SemanticModel.GetDeclaredSymbol(enclosingTypeSyntax, context.CancellationToken);
        return SymbolEqualityComparer.Default.Equals(enclosingSymbol, targetType);
    }

    internal static bool IsDomainPrimitive(INamedTypeSymbol typeSymbol)
    {
        if (typeSymbol.AllInterfaces.Any(static i =>
            i.OriginalDefinition.Name is "IDomainPrimitive" or "IStrongId" or "IGuidStrongId"))
        {
            return true;
        }

        foreach (var attr in typeSymbol.GetAttributes())
        {
            var ac = attr.AttributeClass;
            if (ac is not null &&
                GeneratorSharedCatalog.IsEricksonLopezDomainPrimitiveNamespace(ac.ContainingNamespace) &&
                PublicConstructorBypassAnalyzer.DomainPrimitiveAttributeNames.Contains(ac.Name))
            {
                return true;
            }
        }

        return false;
    }
}
