// Copyright © Erickson Lopez. MIT License.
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
using Microsoft.CodeAnalysis.Rename;

namespace EricksonLopez.DomainPrimitives.Analyzers;

/// <summary>
/// Provides code fixes for <c>DP0015</c> (missing XML documentation) and <c>DP0016</c>
/// (invalid factory method name) reported by <see cref="ApiReviewAnalyzer"/>.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(ApiReviewCodeFixProvider)), Shared]
public sealed class ApiReviewCodeFixProvider : CodeFixProvider
{
    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds => ImmutableArray.Create("DP0015", "DP0016");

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

            if (diagnostic.Id == "DP0015")
            {
                var declaration = root.FindToken(diagnosticSpan.Start).Parent?.FirstAncestorOrSelf<MemberDeclarationSyntax>();
                if (declaration != null)
                {
                    context.RegisterCodeFix(
                        CodeAction.Create(
                            title: "Add XML Documentation",
                            createChangedDocument: c => AddXmlDocumentationAsync(context.Document, declaration, c),
                            equivalenceKey: "AddXmlDocumentation"),
                        diagnostic);
                }
            }
            else if (diagnostic.Id == "DP0016")
            {
                var methodDeclaration = root.FindToken(diagnosticSpan.Start).Parent?.FirstAncestorOrSelf<MethodDeclarationSyntax>();
                if (methodDeclaration != null)
                {
                    var semanticModel = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);
                    var methodSymbol = semanticModel?.GetDeclaredSymbol(methodDeclaration, context.CancellationToken);

                    // Avoid offering a colliding rename to 'Create' if an overload with identical parameter types already exists.
                    bool collidesWithExistingCreate = false;
                    if (methodSymbol?.ContainingType is INamedTypeSymbol containingType)
                    {
                        collidesWithExistingCreate = containingType.GetMembers("Create")
                            .OfType<IMethodSymbol>()
                            .Any(existing =>
                                !SymbolEqualityComparer.Default.Equals(existing, methodSymbol) &&
                                existing.Parameters.Length == methodSymbol.Parameters.Length &&
                                existing.Parameters.Select(static p => p.Type)
                                    .SequenceEqual(methodSymbol.Parameters.Select(static p => p.Type), SymbolEqualityComparer.Default));
                    }

                    if (!collidesWithExistingCreate)
                    {
                        const string newName = "Create";
                        context.RegisterCodeFix(
                            CodeAction.Create(
                                title: $"Rename to '{newName}'",
                                createChangedSolution: c => RenameMethodAsync(context.Document, methodDeclaration, newName, c),
                                equivalenceKey: "RenameFactoryMethod"),
                            diagnostic);
                    }
                }
            }
        }
    }

    internal static string GetMemberName(MemberDeclarationSyntax memberDeclaration) => memberDeclaration switch
    {
        MethodDeclarationSyntax method => method.Identifier.Text,
        PropertyDeclarationSyntax prop => prop.Identifier.Text,
        FieldDeclarationSyntax field when field.Declaration.Variables.Count > 0 => field.Declaration.Variables[0].Identifier.Text,
        _ => "member"
    };

    internal static SyntaxTriviaList CreateXmlDocTrivia(MemberDeclarationSyntax memberDeclaration)
    {
        var name = GetMemberName(memberDeclaration);
        var existingTrivia = memberDeclaration.GetLeadingTrivia();
        bool hasTrailingWhitespace = existingTrivia.Count > 0 && existingTrivia.Last().IsKind(SyntaxKind.WhitespaceTrivia);
        var leadingWhitespace = hasTrailingWhitespace ? existingTrivia.Last().ToString() : string.Empty;

        var xmlDoc = SyntaxFactory.ParseLeadingTrivia(
            $"{leadingWhitespace}/// <summary>\r\n{leadingWhitespace}/// Gets or sets the {name}.\r\n{leadingWhitespace}/// </summary>\r\n");

        int insertIndex = hasTrailingWhitespace ? existingTrivia.Count - 1 : existingTrivia.Count;
        return existingTrivia.InsertRange(insertIndex, xmlDoc);
    }

    private static async Task<Document> AddXmlDocumentationAsync(Document document, MemberDeclarationSyntax memberDeclaration, CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if (root is null) return document;
        var newMember = memberDeclaration.WithLeadingTrivia(CreateXmlDocTrivia(memberDeclaration));
        var newRoot = root.ReplaceNode(memberDeclaration, newMember);

        return document.WithSyntaxRoot(newRoot);
    }

    private static async Task<Solution> RenameMethodAsync(Document document, MethodDeclarationSyntax methodDeclaration, string newName, CancellationToken cancellationToken)
    {
        var semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
        if (semanticModel?.GetDeclaredSymbol(methodDeclaration, cancellationToken) is not IMethodSymbol methodSymbol)
            return document.Project.Solution;

        return await Renamer.RenameSymbolAsync(
            document.Project.Solution,
            methodSymbol,
            new SymbolRenameOptions(),
            newName,
            cancellationToken).ConfigureAwait(false);
    }
}
