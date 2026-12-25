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

namespace EricksonLopez.DomainPrimitives.Dapper.SourceGenerators;

[Generator(LanguageNames.CSharp)]
internal sealed class DapperValueObjectGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var syntaxValueObjects = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (s, _) => s is StructDeclarationSyntax ||
                    (s is RecordDeclarationSyntax rds && rds.ClassOrStructKeyword.IsKind(Microsoft.CodeAnalysis.CSharp.SyntaxKind.StructKeyword)),
                transform: static (ctx, _) => GetValueObjectInfo(ctx))
            .Where(static m => m is not null)
            .Select(static (m, _) => m!)
            .Collect()
            .Select(static (arr, _) => new EquatableSequence<ValueObjectInfo>(arr));

        var referencedValueObjects = context.CompilationProvider
            .Select(static (compilation, _) => new EquatableSequence<ValueObjectInfo>(GetReferencedAssemblyValueObjects(compilation)));

        var combined = syntaxValueObjects.Combine(referencedValueObjects);

        context.RegisterSourceOutput(combined, static (spc, pair) =>
        {
            var all = pair.Left.Values
                .Concat(pair.Right.Values)
                .Distinct()
                .ToImmutableArray();
            ExecuteAll(all, spc);
        });
    }

    private static ImmutableArray<ValueObjectInfo> GetReferencedAssemblyValueObjects(Compilation compilation)
    {
        var results = new List<ValueObjectInfo>();
        foreach (var reference in compilation.References)
        {
            if (compilation.GetAssemblyOrModuleSymbol(reference) is not IAssemblySymbol assemblySymbol)
                continue;

            if (DapperTypeHandlerGenerator.ShouldSkipReferencedAssembly(assemblySymbol))
                continue;

            WalkNamespace(assemblySymbol.GlobalNamespace, results);
        }

        return results.ToImmutableArray();
    }

    private static void WalkNamespace(INamespaceSymbol ns, List<ValueObjectInfo> results)
    {
        foreach (var member in ns.GetMembers())
        {
            if (member is INamespaceSymbol childNs)
            {
                WalkNamespace(childNs, results);
            }
            else if (member is INamedTypeSymbol typeSymbol && typeSymbol.IsValueType)
            {
                if (!DapperTypeHandlerGenerator.IsPubliclyAccessible(typeSymbol))
                    continue;

                var info = GetValueObjectInfoFromSymbol(typeSymbol);
                if (info is not null)
                    results.Add(info);
            }
        }
    }

    private static ValueObjectInfo? GetValueObjectInfo(GeneratorSyntaxContext context)
    {
        var typeDecl = (TypeDeclarationSyntax)context.Node;
        if (context.SemanticModel.GetDeclaredSymbol(typeDecl) is not INamedTypeSymbol symbol)
            return null;

        return GetValueObjectInfoFromSymbol(symbol);
    }

    internal static ValueObjectInfo? GetValueObjectInfoFromSymbol(INamedTypeSymbol symbol)
    {
        if (!symbol.IsValueType)
            return null;

        bool hasValueObject = symbol.GetAttributes().Any(static attr =>
            attr.AttributeClass?.Name == "ValueObjectAttribute" &&
            attr.AttributeClass.ContainingNamespace?.ToDisplayString() == "EricksonLopez.DomainPrimitives");

        bool hasGenerateHandler = !hasValueObject &&
            DapperTypeHandlerGenerator.HasGenerateValueObjectHandlerAttribute(symbol) &&
            !DapperTypeHandlerGenerator.TryGetSingleScalarValueObject(symbol, out _, out _);

        if (!hasValueObject && !hasGenerateHandler)
            return null;

        var properties = new List<ValueObjectProperty>();

        foreach (var member in symbol.GetMembers().OfType<IPropertySymbol>())
        {
            if (member.IsStatic) continue;
            if (member.DeclaredAccessibility != Accessibility.Public) continue;
            if (member.Name == "IsDefault" || member.SetMethod is null) continue;

            string typeName = member.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            string? backingType = null;

            if (member.Type is INamedTypeSymbol namedType)
            {
                var primitiveInterface = namedType.AllInterfaces.FirstOrDefault(static i =>
                    i.Name == "IDomainPrimitive" && i.TypeArguments.Length == 2);

                if (primitiveInterface != null)
                {
                    backingType = primitiveInterface.TypeArguments[1].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
                }
            }

            properties.Add(new ValueObjectProperty(member.Name, typeName, backingType));
        }

        return new ValueObjectInfo(
            symbol.ContainingNamespace.ToDisplayString(),
            symbol.Name,
            new EquatableArray<ValueObjectProperty>(properties.ToImmutableArray()));
    }

    private static void ExecuteAll(ImmutableArray<ValueObjectInfo> infos, SourceProductionContext context)
    {
        if (infos.IsDefaultOrEmpty)
            return;

        var distinct = new List<ValueObjectInfo>();
        var seenFullNames = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in infos
            .OrderBy(static i => i.Namespace, StringComparer.Ordinal)
            .ThenBy(static i => i.TypeName, StringComparer.Ordinal))
        {
            if (seenFullNames.Add($"{item.Namespace}.{item.TypeName}"))
                distinct.Add(item);
        }

        bool emitGenericAlias = distinct.Count == 1;
        var seenShortNames = new HashSet<string>(StringComparer.Ordinal);

        foreach (var info in distinct)
        {
            string safeNs = DapperTypeHandlerGenerator.GetSafeNamespace(info.Namespace);
            string extClassName = seenShortNames.Add(info.TypeName)
                ? $"{info.TypeName}DapperExtensions"
                : $"{safeNs}_{info.TypeName}DapperExtensions";
            string hintName = distinct.Count == 1 && extClassName == $"{info.TypeName}DapperExtensions"
                ? $"{info.TypeName}DapperExtensions.g.cs"
                : $"{safeNs}_{extClassName}.g.cs";

            var code = GenerateValueObjectDapperExtensions(info, emitGenericAlias, extClassName);
            context.AddSource(hintName, SourceText.From(code, Encoding.UTF8));
        }
    }

    internal static string GenerateValueObjectDapperExtensions(
        ValueObjectInfo info,
        bool emitGenericParseAlias = true,
        string? extensionClassName = null)
    {
        extensionClassName ??= $"{info.TypeName}DapperExtensions";
        var fullyQualifiedTypeName = info.Namespace == "<global namespace>"
            ? $"global::{info.TypeName}"
            : $"global::{info.Namespace}.{info.TypeName}";
        var sb = new StringBuilder();

        sb.AppendLine("// <auto-generated />");
        sb.AppendLine("#nullable enable");
        sb.AppendLine();
        sb.AppendLine("namespace EricksonLopez.DomainPrimitives.Dapper.Generated;");
        sb.AppendLine();
        var escapedTypeName = info.TypeName.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
        sb.AppendLine("/// <summary>");
        sb.AppendLine($"/// Provides Dapper parameter and <see cref=\"global::System.Data.IDataRecord\"/> mapping extension methods for <c>{escapedTypeName}</c>.");
        sb.AppendLine("/// </summary>");
        sb.AppendLine("[global::System.CodeDom.Compiler.GeneratedCode(\"EricksonLopez.DomainPrimitives.Dapper.SourceGenerators\", \"4.0.0\")]");
        sb.AppendLine("[global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]");
        sb.AppendLine($"public static class {extensionClassName}");
        sb.AppendLine("{");

        // AddParameters
        sb.AppendLine("    /// <summary>");
        sb.AppendLine($"    /// Adds all public properties of <paramref name=\"value\"/> to <paramref name=\"parameters\"/>.");
        sb.AppendLine("    /// </summary>");
        sb.AppendLine("    /// <param name=\"parameters\">The <see cref=\"global::Dapper.DynamicParameters\"/> bag to populate.</param>");
        sb.AppendLine($"    /// <param name=\"value\">The <c>{escapedTypeName}</c> value object whose properties are added as SQL parameters.</param>");
        sb.AppendLine("    /// <param name=\"prefix\">An optional prefix prepended to each parameter name. Defaults to an empty string.</param>");
        sb.AppendLine($"    public static void AddParameters(this global::Dapper.DynamicParameters parameters, {fullyQualifiedTypeName} value, string prefix = \"\")");
        sb.AppendLine("    {");
        foreach (var prop in info.Properties.Values)
        {
            if (prop.BackingType != null)
            {
                sb.AppendLine($"        parameters.Add($\"{{prefix}}{prop.Name}\", value.{prop.Name}.IsDefault ? (object)global::System.DBNull.Value : value.{prop.Name}.Value);");
            }
            else
            {
                sb.AppendLine($"        parameters.Add($\"{{prefix}}{prop.Name}\", value.{prop.Name});");
            }
        }
        sb.AppendLine("    }");
        sb.AppendLine();

        // Unambiguous Parse{TypeName}
        sb.AppendLine("    /// <summary>");
        sb.AppendLine($"    /// Reads and constructs a validated <c>{escapedTypeName}</c> instance from <paramref name=\"record\"/>.");
        sb.AppendLine("    /// </summary>");
        sb.AppendLine("    /// <param name=\"record\">The <see cref=\"global::System.Data.IDataRecord\"/> row containing the value object columns.</param>");
        sb.AppendLine("    /// <param name=\"prefix\">An optional column name prefix prepended when resolving column ordinals. Defaults to an empty string.</param>");
        sb.AppendLine($"    /// <returns>A validated <c>{escapedTypeName}</c> instance populated from <paramref name=\"record\"/>.</returns>");
        sb.AppendLine($"    public static {fullyQualifiedTypeName} Parse{info.TypeName}(this global::System.Data.IDataRecord record, string prefix = \"\")");
        sb.AppendLine("    {");
        AppendParseBody(sb, info, fullyQualifiedTypeName);
        sb.AppendLine("    }");

        if (emitGenericParseAlias)
        {
            sb.AppendLine();
            sb.AppendLine("    /// <summary>");
            sb.AppendLine($"    /// Reads and constructs a validated <c>{escapedTypeName}</c> instance from <paramref name=\"record\"/>.");
            sb.AppendLine("    /// </summary>");
            sb.AppendLine("    /// <param name=\"record\">The <see cref=\"global::System.Data.IDataRecord\"/> row containing the value object columns.</param>");
            sb.AppendLine("    /// <param name=\"prefix\">An optional column name prefix prepended when resolving column ordinals. Defaults to an empty string.</param>");
            sb.AppendLine($"    /// <returns>A validated <c>{escapedTypeName}</c> instance populated from <paramref name=\"record\"/>.</returns>");
            sb.AppendLine($"    public static {fullyQualifiedTypeName} ParseValueObject(this global::System.Data.IDataRecord record, string prefix = \"\") => Parse{info.TypeName}(record, prefix);");
        }

        sb.AppendLine("}");

        return sb.ToString();
    }

    private static void AppendParseBody(StringBuilder sb, ValueObjectInfo info, string fullyQualifiedTypeName)
    {
        if (info.Properties.Length == 0)
        {
            sb.AppendLine($"        return {fullyQualifiedTypeName}.Create();");
            return;
        }

        foreach (var prop in info.Properties.Values)
        {
            sb.AppendLine($"        var idx_{prop.Name} = record.GetOrdinal($\"{{prefix}}{prop.Name}\");");
            if (prop.BackingType != null)
            {
                sb.AppendLine($"        var val_{prop.Name} = record.IsDBNull(idx_{prop.Name}) ? default : {prop.Type}.Create(({prop.BackingType})record.GetValue(idx_{prop.Name}));");
            }
            else
            {
                sb.AppendLine($"        var val_{prop.Name} = record.IsDBNull(idx_{prop.Name}) ? default : ({prop.Type})record.GetValue(idx_{prop.Name});");
            }
        }

        var args = string.Join(", ", info.Properties.Values.Select(static p => $"val_{p.Name}!"));
        sb.AppendLine($"        return {fullyQualifiedTypeName}.Create({args});");
    }
}
