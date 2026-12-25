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
/// Provides a category-aware code fix for <c>DP0009</c> (missing validation).
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(MissingValidationCodeFixProvider)), Shared]
public sealed class MissingValidationCodeFixProvider : CodeFixProvider
{
    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds => ImmutableArray.Create(
        DiagnosticDescriptors.DP0009_MissingValidation.Id);

    /// <inheritdoc />
    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    /// <inheritdoc />
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null) return;

        foreach (var diagnostic in context.Diagnostics)
        {
            var diagnosticSpan = diagnostic.Location.SourceSpan;
            var node = root.FindToken(diagnosticSpan.Start).Parent?.FirstAncestorOrSelf<TypeDeclarationSyntax>();
            if (node is null) continue;

            bool isNumeric = node.AttributeLists.SelectMany(static l => l.Attributes)
                .Any(static a => a.Name.ToString().Contains("NumericPrimitive"));
            bool isStrongIdString = node.AttributeLists.SelectMany(static l => l.Attributes)
                .Any(static a => a.Name.ToString().Contains("StrongId"));

            if (isNumeric)
            {
                context.RegisterCodeFix(
                    CodeAction.Create(
                        title: "Add [PrimitiveRange(0, int.MaxValue)] validation attribute",
                        createChangedDocument: c => AddValidationAttributeAsync(context.Document, node, "PrimitiveRange", "0, int.MaxValue", c),
                        equivalenceKey: "DP0009_AddRangeAttribute"),
                    diagnostic);
            }
            else if (isStrongIdString)
            {
                context.RegisterCodeFix(
                    CodeAction.Create(
                        title: "Add [MinLength(1)] validation attribute",
                        createChangedDocument: c => AddValidationAttributeAsync(context.Document, node, "MinLength", "1", c),
                        equivalenceKey: "DP0009_AddMinLengthAttribute"),
                    diagnostic);
            }
            else
            {
                context.RegisterCodeFix(
                    CodeAction.Create(
                        title: "Add [NotEmpty] validation attribute",
                        createChangedDocument: c => AddValidationAttributeAsync(context.Document, node, "NotEmpty", null, c),
                        equivalenceKey: "DP0009_AddNotEmptyAttribute"),
                    diagnostic);
            }
        }
    }

    private static async Task<Document> AddValidationAttributeAsync(Document document, TypeDeclarationSyntax node, string attributeNameText, string? argumentsText, CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if (root is null) return document;

        var attributeName = SyntaxFactory.ParseName(attributeNameText);
        var attribute = string.IsNullOrEmpty(argumentsText)
            ? SyntaxFactory.Attribute(attributeName)
            : SyntaxFactory.Attribute(attributeName, SyntaxFactory.ParseAttributeArgumentList($"({argumentsText})"));

        var existingAttr = node.AttributeLists.LastOrDefault();
        var rawLeading = existingAttr?.GetLeadingTrivia() ?? node.GetLeadingTrivia();
        var indentTrivia = SyntaxFactory.TriviaList(
            rawLeading.Reverse().TakeWhile(static t => t.IsKind(SyntaxKind.WhitespaceTrivia)).Reverse());
        var eolTrivia = existingAttr?.GetTrailingTrivia().FirstOrDefault(static t => t.IsKind(SyntaxKind.EndOfLineTrivia))
            ?? root.DescendantTrivia().FirstOrDefault(static t => t.IsKind(SyntaxKind.EndOfLineTrivia));
        var trailingTrivia = eolTrivia != default
            ? SyntaxFactory.TriviaList(eolTrivia)
            : SyntaxFactory.TriviaList(SyntaxFactory.LineFeed);

        var attributeList = SyntaxFactory.AttributeList(SyntaxFactory.SingletonSeparatedList(attribute))
            .WithLeadingTrivia(indentTrivia)
            .WithTrailingTrivia(trailingTrivia);

        var newNode = node.AddAttributeLists(attributeList);
        var newRoot = root.ReplaceNode(node, newNode);

        return document.WithSyntaxRoot(newRoot);
    }
}
