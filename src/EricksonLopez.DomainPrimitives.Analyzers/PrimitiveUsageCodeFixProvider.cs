// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Immutable;
using System.Composition;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace EricksonLopez.DomainPrimitives.Analyzers;

/// <summary>
/// Provides automated code fixes for <c>DP0007</c> (avoid uninitialized domain primitives),
/// replacing default or parameterless constructor invocations with appropriate factory methods or sentinels.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PrimitiveUsageCodeFixProvider)), Shared]
public sealed class PrimitiveUsageCodeFixProvider : CodeFixProvider
{
    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds =>
        ImmutableArray.Create(DiagnosticDescriptors.DP0007_AvoidDefaultConstructor.Id);

    /// <inheritdoc />
    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    /// <inheritdoc />
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null) return;

        var semanticModel = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);
        if (semanticModel is null) return;

        foreach (var diagnostic in context.Diagnostics)
        {
            if (diagnostic.Id != DiagnosticDescriptors.DP0007_AvoidDefaultConstructor.Id)
                continue;

            var rawNode = root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true);
            if (rawNode is null) continue;

            var node = rawNode.FirstAncestorOrSelf<SyntaxNode>(n =>
                n is ObjectCreationExpressionSyntax ||
                n is ImplicitObjectCreationExpressionSyntax ||
                n is DefaultExpressionSyntax ||
                (n is LiteralExpressionSyntax les && les.IsKind(SyntaxKind.DefaultLiteralExpression)));

            if (node is null) continue;

            INamedTypeSymbol? namedType = null;
            if (node is ObjectCreationExpressionSyntax oces)
            {
                namedType = semanticModel.GetTypeInfo(oces, context.CancellationToken).Type as INamedTypeSymbol;
            }
            else if (node is ImplicitObjectCreationExpressionSyntax ioces)
            {
                namedType = semanticModel.GetTypeInfo(ioces, context.CancellationToken).Type as INamedTypeSymbol;
            }
            else if (node is DefaultExpressionSyntax des)
            {
                namedType = semanticModel.GetTypeInfo(des, context.CancellationToken).Type as INamedTypeSymbol;
            }
            else if (node is LiteralExpressionSyntax les && les.IsKind(SyntaxKind.DefaultLiteralExpression))
            {
                namedType = semanticModel.GetTypeInfo(les, context.CancellationToken).Type as INamedTypeSymbol;
            }

            if (namedType is null) continue;

            var typeName = namedType.Name;
            var hasParameterlessCreate = namedType.GetMembers("Create")
                .OfType<IMethodSymbol>()
                .Any(m => m.IsStatic && m.Parameters.Length == 0);

            var hasEmptyMember = namedType.GetMembers("Empty")
                .Any(m => m.IsStatic && (m is IPropertySymbol || m is IFieldSymbol));

            if (hasParameterlessCreate)
            {
                context.RegisterCodeFix(
                    CodeAction.Create(
                        title: $"Use '{typeName}.Create()' factory method",
                        createChangedDocument: c => ReplaceWithExpressionAsync(context.Document, node, $"{typeName}.Create()", c),
                        equivalenceKey: "DP0007_UseCreate"),
                    diagnostic);
            }

            if (hasEmptyMember)
            {
                context.RegisterCodeFix(
                    CodeAction.Create(
                        title: $"Use '{typeName}.Empty' sentinel",
                        createChangedDocument: c => ReplaceWithExpressionAsync(context.Document, node, $"{typeName}.Empty", c),
                        equivalenceKey: "DP0007_UseEmpty"),
                    diagnostic);
            }

            if (!hasParameterlessCreate)
            {
                context.RegisterCodeFix(
                    CodeAction.Create(
                        title: $"Use '{typeName}.Create(...)' factory method",
                        createChangedDocument: c => ReplaceWithExpressionAsync(context.Document, node, $"{typeName}.Create(default!)", c),
                        equivalenceKey: "DP0007_UseCreateWithArg"),
                    diagnostic);
            }
        }
    }

    private static async Task<Document> ReplaceWithExpressionAsync(
        Document document,
        SyntaxNode targetNode,
        string replacementCode,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if (root is null) return document;

        var newExpression = SyntaxFactory.ParseExpression(replacementCode)
            .WithTriviaFrom(targetNode);
        var newRoot = root.ReplaceNode(targetNode, newExpression);
        return document.WithSyntaxRoot(newRoot);
    }
}
