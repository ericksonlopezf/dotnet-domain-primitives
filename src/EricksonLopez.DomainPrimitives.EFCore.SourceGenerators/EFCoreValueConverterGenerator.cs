// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using EricksonLopez.DomainPrimitives.Internal;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace EricksonLopez.DomainPrimitives.EFCore.SourceGenerators;

[Generator(LanguageNames.CSharp)]
internal sealed class EFCoreValueConverterGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var syntaxPrimitives = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (s, _) => s is StructDeclarationSyntax or RecordDeclarationSyntax,
                transform: static (ctx, _) => GetDomainPrimitiveInfo(ctx))
            .Where(static m => m.HasValue)
            .Select(static (m, _) => m!.Value)
            .Collect()
            .Select(static (arr, _) => new EquatableSequence<PrimitiveInfo>(arr));

        var referencedPrimitives = context.CompilationProvider
            .Select(static (compilation, _) => new EquatableSequence<PrimitiveInfo>(GetReferencedAssemblyPrimitives(compilation)));

        var combined = syntaxPrimitives.Combine(referencedPrimitives);

        context.RegisterSourceOutput(combined,
            static (spc, pair) =>
            {
                var all = pair.Left.Values
                    .Concat(pair.Right.Values)
                    .Distinct()
                    .ToImmutableArray();
                Execute(all, spc);
            });
    }

    private static ImmutableArray<PrimitiveInfo> GetReferencedAssemblyPrimitives(Compilation compilation)
    {
        var results = new List<PrimitiveInfo>();
        foreach (var reference in compilation.References)
        {
            if (compilation.GetAssemblyOrModuleSymbol(reference) is not IAssemblySymbol assemblySymbol)
                continue;

            if (assemblySymbol.Name is "EricksonLopez.DomainPrimitives" or "EricksonLopez.DomainPrimitives.Abstractions")
                continue;

            if (!GeneratorAssemblyHelpers.ReferencesDomainPrimitives(assemblySymbol))
                continue;

            WalkNamespace(assemblySymbol.GlobalNamespace, results);
        }

        return results.ToImmutableArray();
    }

    private static void WalkNamespace(INamespaceSymbol ns, List<PrimitiveInfo> results)
    {
        foreach (var member in ns.GetMembers())
        {
            if (member is INamespaceSymbol childNs)
            {
                WalkNamespace(childNs, results);
            }
            else if (member is INamedTypeSymbol typeSymbol)
            {
                WalkType(typeSymbol, results);
            }
        }
    }

    private static void WalkType(INamedTypeSymbol typeSymbol, List<PrimitiveInfo> results)
    {
        if (typeSymbol.DeclaredAccessibility != Accessibility.Public)
            return;

        if (typeSymbol.IsValueType)
        {
            var info = GetPrimitiveInfoFromSymbol(typeSymbol, assemblyDefaultMaxLength: null);
            if (info.HasValue)
                results.Add(info.Value);
        }

        foreach (var nested in typeSymbol.GetTypeMembers())
        {
            WalkType(nested, results);
        }
    }

    internal static bool IsDomainPrimitiveAttribute(AttributeData a)
    {
        var ns = a.AttributeClass?.ContainingNamespace?.ToDisplayString();
        if (ns == null || !ns.StartsWith("EricksonLopez.DomainPrimitives", StringComparison.Ordinal))
            return false;

        var name = a.AttributeClass?.Name;
        return name is not "EFCoreAttribute"
            and not "DapperAttribute"
            and not "OpenApiAttribute"
            and not "DomainPrimitivesDefaultsAttribute"
            and not "AspNetCoreAttribute"
            and not "ValueObjectAttribute";
    }

    private static bool IsPrimaryPrimitiveAttribute(AttributeData a)
    {
        if (!IsDomainPrimitiveAttribute(a))
            return false;

        var name = a.AttributeClass?.Name;
        return name is "StringPrimitiveAttribute"
            or "NumericPrimitiveAttribute"
            or "DatePrimitiveAttribute"
            or "StrongIdAttribute"
            or "SmartEnumAttribute"
            || GeneratorSharedCatalog.TryGetShortcutMetadata(name, out _);
    }

    internal static PrimitiveInfo? GetDomainPrimitiveInfo(GeneratorSyntaxContext context)
    {
        var typeDecl = (TypeDeclarationSyntax)context.Node;
        if (context.SemanticModel.GetDeclaredSymbol(typeDecl) is not INamedTypeSymbol symbol || !symbol.IsValueType)
            return null;

        int? assemblyMaxLen = ExtractAssemblyMaxLength(context.SemanticModel.Compilation);
        return GetPrimitiveInfoFromSymbol(symbol, assemblyMaxLen);
    }

    private static int? ExtractAssemblyMaxLength(Compilation compilation)
    {
        foreach (var attr in compilation.Assembly.GetAttributes())
        {
            if (attr.AttributeClass?.Name is "DomainPrimitivesDefaultsAttribute" or "DomainPrimitivesDefaults")
            {
                foreach (var named in attr.NamedArguments)
                {
                    if (named.Key == "MaxLength" && named.Value.Value is int ml && ml > 0)
                        return ml;
                }
            }
        }
        return null;
    }

    internal static PrimitiveInfo? GetPrimitiveInfoFromSymbol(INamedTypeSymbol symbol, int? assemblyDefaultMaxLength)
    {
        if (!symbol.IsValueType)
            return null;

        var attributes = symbol.GetAttributes();
        if (attributes.Any(static a => a.AttributeClass?.Name == "ValueObjectAttribute" &&
                                       a.AttributeClass.ContainingNamespace?.ToDisplayString().StartsWith("EricksonLopez.DomainPrimitives", StringComparison.Ordinal) == true))
        {
            return null;
        }

        var primitiveAttr = attributes.FirstOrDefault(IsPrimaryPrimitiveAttribute);
        if (primitiveAttr == null)
            return null;

        string backingType = "string";
        int? maxLength = null;
        int? precision = null;
        int? scale = null;

        var attrClass = primitiveAttr.AttributeClass!;
        var attrName = attrClass.Name;

        if (attrName is "StrongIdAttribute" or "NumericPrimitiveAttribute")
        {
            if (attrClass.IsGenericType)
            {
                var typeArg = attrClass.TypeArguments[0];
                backingType = FormatBackingType(typeArg);
            }

            if (attrName == "NumericPrimitiveAttribute" && backingType == "decimal")
            {
                precision = 18;
                scale = 4;
            }
        }
        else if (attrName == "DatePrimitiveAttribute")
        {
            backingType = "global::System.DateOnly";
            var kindArg = primitiveAttr.NamedArguments.FirstOrDefault(static kvp => kvp.Key == "Kind").Value;
            if (!kindArg.IsNull && kindArg.Value is int kindInt)
            {
                backingType = GeneratorSharedCatalog.ResolveDatePrimitiveKindBackingType(kindInt);
            }
        }
        else if (GeneratorSharedCatalog.TryGetShortcutMetadata(attrName, out var shortcutMeta))
        {
            backingType = shortcutMeta.BackingType;
            maxLength = shortcutMeta.ExactLength ?? shortcutMeta.MaxLength;
            precision = shortcutMeta.Precision;
            scale = shortcutMeta.Scale;
        }
        else if (attrName == "SmartEnumAttribute")
        {
            if (attrClass.IsGenericType)
            {
                var typeArg = attrClass.TypeArguments[0];
                backingType = FormatBackingType(typeArg);
            }
            else
            {
                backingType = "int";
            }
        }

        foreach (var attr in attributes)
        {
            var name = attr.AttributeClass?.Name;
            if (name == "MaxLengthAttribute" && attr.ConstructorArguments.Length > 0 && attr.ConstructorArguments[0].Value is int max)
            {
                maxLength = max;
            }
            else if (name == "LengthAttribute" && attr.ConstructorArguments.Length >= 2 && attr.ConstructorArguments[1].Value is int lMax)
            {
                maxLength = lMax;
            }
            else if (name == "ExactLengthAttribute" && attr.ConstructorArguments.Length > 0 && attr.ConstructorArguments[0].Value is int exact)
            {
                maxLength = exact;
            }
        }

        if (maxLength is null && backingType == "string" && assemblyDefaultMaxLength.HasValue)
        {
            maxLength = assemblyDefaultMaxLength;
        }

        string containingPrefix = BuildContainingTypePrefix(symbol);

        return new PrimitiveInfo(
            symbol.ContainingNamespace.ToDisplayString(),
            symbol.Name,
            backingType,
            attrName == "SmartEnumAttribute",
            maxLength,
            precision,
            scale,
            containingPrefix);
    }

    private static string FormatBackingType(ITypeSymbol typeArg)
    {
        if (typeArg.ContainingNamespace?.ToDisplayString() == "System" && typeArg.Name == "Guid")
        {
            return "global::System.Guid";
        }
        return typeArg.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    }

    private static string BuildContainingTypePrefix(INamedTypeSymbol symbol)
    {
        if (symbol.ContainingType is null)
            return string.Empty;

        var parts = new List<string>();
        var current = symbol.ContainingType;
        while (current is not null)
        {
            parts.Insert(0, current.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat));
            current = current.ContainingType;
        }
        return string.Join(".", parts);
    }

    internal static string GenerateConverterSource(PrimitiveInfo primitive, string? converterClassName = null)
    {
        converterClassName ??= $"{primitive.SafeTypeIdentifier}ValueConverter";
        string comparerClassName = converterClassName.EndsWith("ValueConverter", StringComparison.Ordinal)
            ? converterClassName.Substring(0, converterClassName.Length - "ValueConverter".Length) + "ValueComparer"
            : $"{converterClassName}Comparer";

        string typeRef = primitive.Namespace == "<global namespace>"
            ? $"global::{primitive.QualifiedInNamespace}"
            : $"global::{primitive.Namespace}.{primitive.QualifiedInNamespace}";

        var escapedQualifiedName = primitive.QualifiedInNamespace.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
        var sb = new StringBuilder();
        sb.AppendLine("// <auto-generated />");
        sb.AppendLine("#nullable enable");
        sb.AppendLine();
        sb.AppendLine("namespace EricksonLopez.DomainPrimitives.EFCore.Generated;");
        sb.AppendLine();
        sb.AppendLine("/// <summary>");
        sb.AppendLine($"/// Provides an Entity Framework Core <see cref=\"global::Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter{{TModel, TProvider}}\"/> for the <c>{escapedQualifiedName}</c> domain primitive.");
        sb.AppendLine("/// </summary>");
        sb.AppendLine("[global::System.CodeDom.Compiler.GeneratedCode(\"EricksonLopez.DomainPrimitives.EFCore.SourceGenerators\", \"4.0.0\")]");
        sb.AppendLine("[global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]");
        sb.AppendLine($"public sealed class {converterClassName} : global::Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<{typeRef}, {primitive.BackingType}>");
        sb.AppendLine("{");
        sb.AppendLine("    /// <summary>");
        sb.AppendLine($"    /// Initializes a new instance of the <see cref=\"{converterClassName}\"/> class with default mapping hints.");
        sb.AppendLine("    /// </summary>");
        sb.AppendLine($"    public {converterClassName}() : this(null)");
        sb.AppendLine("    {");
        sb.AppendLine("    }");
        sb.AppendLine();
        sb.AppendLine("    /// <summary>");
        sb.AppendLine($"    /// Initializes a new instance of the <see cref=\"{converterClassName}\"/> class with optional <paramref name=\"mappingHints\"/>.");
        sb.AppendLine("    /// </summary>");
        sb.AppendLine("    /// <param name=\"mappingHints\">Optional Entity Framework Core mapping hints for facet configuration.</param>");
        sb.AppendLine($"    public {converterClassName}(global::Microsoft.EntityFrameworkCore.Storage.ValueConversion.ConverterMappingHints? mappingHints)");
        sb.AppendLine("        : base(");
        sb.AppendLine("            model => model.Value,");
        string factoryMethod = primitive.IsSmartEnum ? "FromValue" : "Create";
        sb.AppendLine($"            provider => {typeRef}.{factoryMethod}(provider),");
        sb.AppendLine("            mappingHints)");
        sb.AppendLine("    {");
        sb.AppendLine("    }");
        sb.AppendLine("}");
        sb.AppendLine();
        sb.AppendLine("/// <summary>");
        sb.AppendLine($"/// Provides an Entity Framework Core <see cref=\"global::Microsoft.EntityFrameworkCore.ChangeTracking.ValueComparer{{T}}\"/> for the <c>{escapedQualifiedName}</c> domain primitive.");
        sb.AppendLine("/// </summary>");
        sb.AppendLine("[global::System.CodeDom.Compiler.GeneratedCode(\"EricksonLopez.DomainPrimitives.EFCore.SourceGenerators\", \"4.0.0\")]");
        sb.AppendLine("[global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]");
        sb.AppendLine($"public sealed class {comparerClassName} : global::Microsoft.EntityFrameworkCore.ChangeTracking.ValueComparer<{typeRef}>");
        sb.AppendLine("{");
        sb.AppendLine("    /// <summary>");
        sb.AppendLine($"    /// Initializes a new instance of the <see cref=\"{comparerClassName}\"/> class.");
        sb.AppendLine("    /// </summary>");
        sb.AppendLine($"    public {comparerClassName}()");
        sb.AppendLine("        : base(");
        sb.AppendLine("            (left, right) => left.Equals(right),");
        sb.AppendLine("            value => value.GetHashCode(),");
        sb.AppendLine("            value => value)");
        sb.AppendLine("    {");
        sb.AppendLine("    }");
        sb.AppendLine("}");
        return sb.ToString();
    }

    internal static string GenerateExtensionsSource(IEnumerable<PrimitiveInfo> primitives)
    {
        var entries = BuildDisambiguatedEntries(primitives);
        return GenerateExtensionsSourceFromEntries(entries);
    }

    private static string GenerateExtensionsSourceFromEntries(
        IReadOnlyList<(PrimitiveInfo Primitive, string ConverterClassName, string ComparerClassName, string HintName)> entries)
    {
        var sb = new StringBuilder();
        sb.AppendLine("// <auto-generated />");
        sb.AppendLine("#nullable enable");
        sb.AppendLine("using global::Microsoft.EntityFrameworkCore;");
        sb.AppendLine();
        sb.AppendLine("namespace EricksonLopez.DomainPrimitives.EFCore.Generated;");
        sb.AppendLine();
        sb.AppendLine("/// <summary>");
        sb.AppendLine("/// Provides extension methods for registering generated Entity Framework Core value converters and value comparers.");
        sb.AppendLine("/// </summary>");
        sb.AppendLine("[global::System.CodeDom.Compiler.GeneratedCode(\"EricksonLopez.DomainPrimitives.EFCore.SourceGenerators\", \"4.0.0\")]");
        sb.AppendLine("[global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]");
        sb.AppendLine("public static class DomainPrimitivesEFCoreExtensions");
        sb.AppendLine("{");
        sb.AppendLine("    /// <summary>");
        sb.AppendLine("    /// Configures all generated value converters, value comparers, maximum lengths, and numeric precision facets on <paramref name=\"configurationBuilder\"/>.");
        sb.AppendLine("    /// Call this inside <c>DbContext.ConfigureConventions</c>.");
        sb.AppendLine("    /// </summary>");
        sb.AppendLine("    /// <param name=\"configurationBuilder\">The <see cref=\"global::Microsoft.EntityFrameworkCore.ModelConfigurationBuilder\"/> to configure.</param>");
        sb.AppendLine("    public static void ConfigureDomainPrimitives(this global::Microsoft.EntityFrameworkCore.ModelConfigurationBuilder configurationBuilder)");
        sb.AppendLine("    {");
        foreach (var entry in entries)
        {
            var primitive = entry.Primitive;
            string typeRef = primitive.Namespace == "<global namespace>"
                ? $"global::{primitive.QualifiedInNamespace}"
                : $"global::{primitive.Namespace}.{primitive.QualifiedInNamespace}";
            sb.AppendLine($"        configurationBuilder.Properties<{typeRef}>()");
            sb.AppendLine($"            .HaveConversion<{entry.ConverterClassName}, {entry.ComparerClassName}>()");
            if (primitive.MaxLength.HasValue)
            {
                sb.AppendLine($"            .HaveMaxLength({primitive.MaxLength.Value})");
            }
            if (primitive.Precision.HasValue && primitive.Scale.HasValue)
            {
                sb.AppendLine($"            .HavePrecision({primitive.Precision.Value}, {primitive.Scale.Value})");
            }
            sb.AppendLine("            ;");
        }
        sb.AppendLine("    }");
        sb.AppendLine("}");
        return sb.ToString();
    }

    private static List<(PrimitiveInfo Primitive, string ConverterClassName, string ComparerClassName, string HintName)> BuildDisambiguatedEntries(
        IEnumerable<PrimitiveInfo> primitives)
    {
        var result = new List<(PrimitiveInfo, string, string, string)>();
        var seenFullNames = new HashSet<string>(StringComparer.Ordinal);
        var seenShortIdentifiers = new HashSet<string>(StringComparer.Ordinal);

        foreach (var primitive in primitives.Distinct())
        {
            string fullKey = $"{primitive.Namespace}.{primitive.QualifiedInNamespace}";
            if (!seenFullNames.Add(fullKey))
                continue;

            string safeNs = primitive.Namespace == "<global namespace>"
                ? "Global"
                : primitive.Namespace.Replace('.', '_').Replace('<', '_').Replace('>', '_');

            string baseId = seenShortIdentifiers.Add(primitive.SafeTypeIdentifier)
                ? primitive.SafeTypeIdentifier
                : $"{safeNs}_{primitive.SafeTypeIdentifier}";

            string converterName = $"{baseId}ValueConverter";
            string comparerName = $"{baseId}ValueComparer";
            string hintName = $"{safeNs}_{converterName}.g.cs";

            result.Add((primitive, converterName, comparerName, hintName));
        }

        return result;
    }

    private static void Execute(ImmutableArray<PrimitiveInfo> primitives, SourceProductionContext context)
    {
        if (primitives.IsDefaultOrEmpty) return;

        var entries = BuildDisambiguatedEntries(primitives);

        foreach (var entry in entries)
        {
            var source = GenerateConverterSource(entry.Primitive, entry.ConverterClassName);
            context.AddSource(entry.HintName, SourceText.From(source, Encoding.UTF8));
        }

        var extSource = GenerateExtensionsSourceFromEntries(entries);
        context.AddSource("DomainPrimitivesEFCoreExtensions.g.cs", SourceText.From(extSource, Encoding.UTF8));
    }
}
