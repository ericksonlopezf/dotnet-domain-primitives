// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Threading;
using EricksonLopez.DomainPrimitives.Generators.Models;
using EricksonLopez.DomainPrimitives.Internal;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace EricksonLopez.DomainPrimitives.Generators;

/// <summary>
/// Incremental diagnostic emitter for generator-level contract violations (<c>DP1001</c>–<c>DP1005</c>),
/// guaranteeing compile-time diagnostics even when <c>EricksonLopez.DomainPrimitives.Analyzers</c> is not loaded.
/// </summary>
[Generator(LanguageNames.CSharp)]
internal sealed class GeneratorValidationDiagnosticsGenerator : IIncrementalGenerator
{
    private static readonly HashSet<string> SupportedNumericBackingTypes = new(StringComparer.Ordinal)
    {
        "byte", "sbyte", "short", "ushort", "int", "uint", "long", "ulong",
        "float", "double", "decimal", "System.Half", "Half", "nint", "nuint", "System.IntPtr", "System.UIntPtr"
    };

    private sealed record DiagnosticRecord(
        string Id,
        string Arg0,
        string Arg1,
        string Arg2,
        string FilePath,
        int SpanStart,
        int SpanLength,
        int StartLine,
        int StartCharacter,
        int EndLine,
        int EndCharacter) : IEquatable<DiagnosticRecord>;

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var provider = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (node, _) => node is TypeDeclarationSyntax { AttributeLists.Count: > 0 },
                transform: static (ctx, ct) => InspectTypeDeclaration(ctx.SemanticModel, (TypeDeclarationSyntax)ctx.Node, ct))
            .Where(static items => items.Length > 0);

        context.RegisterSourceOutput(provider, static (spc, items) =>
        {
            foreach (var item in items.Values)
            {
                var descriptor = item.Id switch
                {
                    "DP1001" => DiagnosticDescriptors.TypeMustBePartial,
                    "DP1002" => DiagnosticDescriptors.TypeMustBeReadonlyRecordStruct,
                    "DP1003" => DiagnosticDescriptors.UnsupportedBackingType,
                    "DP1004" => DiagnosticDescriptors.ConflictingAttributes,
                    _ => DiagnosticDescriptors.InvalidAttributeParameter
                };

                var location = string.IsNullOrEmpty(item.FilePath)
                    ? Location.None
                    : Location.Create(
                        item.FilePath,
                        new TextSpan(item.SpanStart, item.SpanLength),
                        new LinePositionSpan(
                            new LinePosition(item.StartLine, item.StartCharacter),
                            new LinePosition(item.EndLine, item.EndCharacter)));

                object[] args = item.Id switch
                {
                    "DP1001" or "DP1002" or "DP1005" => new object[] { item.Arg0 },
                    "DP1003" => new object[] { item.Arg0, item.Arg1 },
                    "DP1004" => new object[] { item.Arg0, item.Arg1, item.Arg2 },
                    _ => Array.Empty<object>()
                };

                spc.ReportDiagnostic(Diagnostic.Create(descriptor, location, args));
            }
        });
    }

    private static EquatableArray<DiagnosticRecord> InspectTypeDeclaration(
        SemanticModel semanticModel,
        TypeDeclarationSyntax typeDecl,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        if (semanticModel.GetDeclaredSymbol(typeDecl, ct) is not INamedTypeSymbol symbol)
            return default;

        var domainMainCategories = new List<string>();
        AttributeData? strongIdAttr = null;
        AttributeData? numericAttr = null;

        foreach (var attr in symbol.GetAttributes())
        {
            if (attr.AttributeClass is not INamedTypeSymbol ac ||
                !GeneratorSharedCatalog.IsEricksonLopezDomainPrimitiveNamespace(ac.ContainingNamespace))
            {
                continue;
            }

            string name = ac.Name;
            if (name == "StrongIdAttribute")
            {
                domainMainCategories.Add("StrongId");
                strongIdAttr = attr;
            }
            else if (name == "StringPrimitiveAttribute")
            {
                domainMainCategories.Add("StringPrimitive");
            }
            else if (name == "NumericPrimitiveAttribute")
            {
                domainMainCategories.Add("NumericPrimitive");
                numericAttr = attr;
            }
            else if (name == "DatePrimitiveAttribute")
            {
                domainMainCategories.Add("DatePrimitive");
            }
            else if (name == "ValueObjectAttribute")
            {
                domainMainCategories.Add("ValueObject");
            }
            else if (name == "SmartEnumAttribute")
            {
                domainMainCategories.Add("SmartEnum");
            }
            else if (GeneratorSharedCatalog.TryGetShortcutMetadata(name, out var shortcut))
            {
                domainMainCategories.Add($"{shortcut.Category}Shortcut({shortcut.ShortcutName})");
            }
        }

        if (domainMainCategories.Count == 0)
            return default;

        var results = ImmutableArray.CreateBuilder<DiagnosticRecord>();
        var idLoc = typeDecl.Identifier.GetLocation();

        if (!typeDecl.IsKind(SyntaxKind.RecordStructDeclaration) || !typeDecl.Modifiers.Any(SyntaxKind.ReadOnlyKeyword))
        {
            results.Add(CreateRecord("DP1002", idLoc, symbol.Name, string.Empty, string.Empty));
            return new EquatableArray<DiagnosticRecord>(results.ToImmutable());
        }

        if (!typeDecl.Modifiers.Any(SyntaxKind.PartialKeyword))
        {
            results.Add(CreateRecord("DP1001", idLoc, symbol.Name, string.Empty, string.Empty));
        }

        // DP1003 & DP1005: Backing type and UuidVersion validation for StrongId<T>
        if (strongIdAttr?.AttributeClass is { TypeArguments.Length: 1 } sidClass)
        {
            var resolved = GeneratorHelpers.ResolveSpecialType(sidClass.TypeArguments[0]);
            var loc = strongIdAttr.ApplicationSyntaxReference?.GetSyntax(ct).GetLocation() ?? idLoc;
            if (resolved is not ("int" or "long" or "string" or "Guid" or "System.Guid"))
            {
                results.Add(CreateRecord("DP1003", loc, resolved, symbol.Name, string.Empty));
            }

            foreach (var named in strongIdAttr.NamedArguments)
            {
                if (named.Key == "UuidVersion" && named.Value.Value is int uv)
                {
                    if (uv is not (4 or 7))
                    {
                        results.Add(CreateRecord("DP1005", loc, $"Unsupported UuidVersion '{uv}' on '{symbol.Name}'. Supported values are UuidVersion.V4 (4) and UuidVersion.V7 (7).", string.Empty, string.Empty));
                    }
                    else if (uv != 4 && resolved is not ("Guid" or "System.Guid"))
                    {
                        results.Add(CreateRecord("DP1005", loc, $"UuidVersion can only be configured on Guid-backed [StrongId<Guid>] primitives, not on '{symbol.Name}' ('{resolved}').", string.Empty, string.Empty));
                    }
                }
            }
        }

        if (numericAttr?.AttributeClass is { TypeArguments.Length: 1 } numClass)
        {
            var resolved = GeneratorHelpers.ResolveSpecialType(numClass.TypeArguments[0]);
            if (!SupportedNumericBackingTypes.Contains(resolved))
            {
                var loc = numericAttr.ApplicationSyntaxReference?.GetSyntax(ct).GetLocation() ?? idLoc;
                results.Add(CreateRecord("DP1003", loc, resolved, symbol.Name, string.Empty));
            }
        }

        // DP1004: Conflicting distinct primitive category attributes (e.g. [StrongId<Guid>] + [StringPrimitive] or [Email] + [Money])
        string? firstRoot = null;
        string? firstLabel = null;
        foreach (var cat in domainMainCategories)
        {
            string root = cat.StartsWith("String", StringComparison.Ordinal) ? "String"
                : cat.StartsWith("Numeric", StringComparison.Ordinal) ? "Numeric"
                : cat.StartsWith("Date", StringComparison.Ordinal) ? "Date"
                : cat;
            if (firstRoot is null)
            {
                firstRoot = root;
                firstLabel = cat;
            }
            else if (firstRoot != root)
            {
                results.Add(CreateRecord("DP1004", idLoc, firstLabel!, cat, symbol.Name));
                break;
            }
        }

        return new EquatableArray<DiagnosticRecord>(results.ToImmutable());
    }

    private static DiagnosticRecord CreateRecord(string id, Location location, string arg0, string arg1, string arg2)
    {
        var lineSpan = location.GetLineSpan();
        return new DiagnosticRecord(
            id,
            arg0,
            arg1,
            arg2,
            location.SourceTree?.FilePath ?? string.Empty,
            location.SourceSpan.Start,
            location.SourceSpan.Length,
            lineSpan.StartLinePosition.Line,
            lineSpan.StartLinePosition.Character,
            lineSpan.EndLinePosition.Line,
            lineSpan.EndLinePosition.Character);
    }
}
