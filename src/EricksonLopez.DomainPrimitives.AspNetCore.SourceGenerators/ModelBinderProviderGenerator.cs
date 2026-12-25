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

namespace EricksonLopez.DomainPrimitives.AspNetCore.SourceGenerators;

[Generator(LanguageNames.CSharp)]
internal sealed class ModelBinderProviderGenerator : IIncrementalGenerator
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
            var info = GetPrimitiveInfoFromSymbol(typeSymbol);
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
        return name is not "AspNetCoreAttribute"
            and not "EFCoreAttribute"
            and not "DapperAttribute"
            and not "OpenApiAttribute"
            and not "DomainPrimitivesDefaultsAttribute";
    }

    internal static PrimitiveInfo? GetDomainPrimitiveInfo(GeneratorSyntaxContext context)
    {
        var typeDecl = (TypeDeclarationSyntax)context.Node;
        if (context.SemanticModel.GetDeclaredSymbol(typeDecl) is not INamedTypeSymbol symbol || !symbol.IsValueType)
            return null;

        return GetPrimitiveInfoFromSymbol(symbol);
    }

    internal static PrimitiveInfo? GetPrimitiveInfoFromSymbol(INamedTypeSymbol symbol)
    {
        if (!symbol.IsValueType)
            return null;

        if (!symbol.GetAttributes().Any(IsDomainPrimitiveAttribute) &&
            !symbol.AllInterfaces.Any(static i => i.Name == "IDomainPrimitive" && i.ContainingNamespace?.ToDisplayString() == "EricksonLopez.DomainPrimitives"))
        {
            return null;
        }

        string containingPrefix = BuildContainingTypePrefix(symbol);
        return new PrimitiveInfo(symbol.ContainingNamespace.ToDisplayString(), symbol.Name, containingPrefix);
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

    internal static string GenerateSourceCode(IEnumerable<PrimitiveInfo> primitives)
    {
        var sb = new StringBuilder();
        sb.AppendLine("// <auto-generated />");
        sb.AppendLine("#nullable enable");
        sb.AppendLine();
        sb.AppendLine("namespace EricksonLopez.DomainPrimitives.AspNetCore.Generated;");
        sb.AppendLine();
        sb.AppendLine("/// <summary>");
        sb.AppendLine("/// Provides a source-generated <see cref=\"global::Microsoft.AspNetCore.Mvc.ModelBinding.IModelBinderProvider\"/> that maps domain primitives without reflection.");
        sb.AppendLine("/// </summary>");
        sb.AppendLine("[global::System.CodeDom.Compiler.GeneratedCode(\"EricksonLopez.DomainPrimitives.AspNetCore.SourceGenerators\", \"4.0.0\")]");
        sb.AppendLine("[global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]");
        sb.AppendLine("public sealed class GeneratedDomainPrimitiveModelBinderProvider : global::Microsoft.AspNetCore.Mvc.ModelBinding.IModelBinderProvider");
        sb.AppendLine("{");
        sb.AppendLine("    private readonly global::System.Collections.Generic.Dictionary<global::System.Type, global::Microsoft.AspNetCore.Mvc.ModelBinding.IModelBinder> _binders = new()");
        sb.AppendLine("    {");

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var primitive in primitives.Distinct())
        {
            string fqdn = primitive.QualifiedTypeName;
            if (!seen.Add(fqdn))
                continue;
            string globalFqdn = $"global::{fqdn}";
            sb.AppendLine($"        {{ typeof({globalFqdn}), new global::EricksonLopez.DomainPrimitives.AspNetCore.DomainPrimitiveModelBinder<{globalFqdn}>() }},");
        }

        sb.AppendLine("    };");
        sb.AppendLine();
        sb.AppendLine("    /// <summary>");
        sb.AppendLine("    /// Returns the source-generated <see cref=\"global::Microsoft.AspNetCore.Mvc.ModelBinding.IModelBinder\"/> for the target domain primitive type, if registered.");
        sb.AppendLine("    /// </summary>");
        sb.AppendLine("    /// <param name=\"context\">The <see cref=\"global::Microsoft.AspNetCore.Mvc.ModelBinding.ModelBinderProviderContext\"/> describing the model to bind.</param>");
        sb.AppendLine("    /// <returns>The matching <see cref=\"global::Microsoft.AspNetCore.Mvc.ModelBinding.IModelBinder\"/> instance, or <see langword=\"null\"/> when the model type is not a generated domain primitive.</returns>");
        sb.AppendLine("    /// <exception cref=\"global::System.ArgumentNullException\"><paramref name=\"context\"/> is <see langword=\"null\"/>.</exception>");
        sb.AppendLine("    public global::Microsoft.AspNetCore.Mvc.ModelBinding.IModelBinder? GetBinder(global::Microsoft.AspNetCore.Mvc.ModelBinding.ModelBinderProviderContext context)");
        sb.AppendLine("    {");
        sb.AppendLine("        global::System.ArgumentNullException.ThrowIfNull(context);");
        sb.AppendLine("        if (_binders.TryGetValue(context.Metadata.UnderlyingOrModelType, out var binder))");
        sb.AppendLine("        {");
        sb.AppendLine("            return binder;");
        sb.AppendLine("        }");
        sb.AppendLine("        return null;");
        sb.AppendLine("    }");
        sb.AppendLine("}");
        sb.AppendLine();
        sb.AppendLine("/// <summary>");
        sb.AppendLine("/// Provides extension methods for registering source-generated domain primitive model binders.");
        sb.AppendLine("/// </summary>");
        sb.AppendLine("[global::System.CodeDom.Compiler.GeneratedCode(\"EricksonLopez.DomainPrimitives.AspNetCore.SourceGenerators\", \"4.0.0\")]");
        sb.AppendLine("[global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]");
        sb.AppendLine("public static class GeneratedDomainPrimitivesServiceCollectionExtensions");
        sb.AppendLine("{");
            sb.AppendLine("    /// <summary>");
        sb.AppendLine("    /// Registers the source-generated domain primitive model binder provider and fallback MVC conventions.");
        sb.AppendLine("    /// </summary>");
        sb.AppendLine("    /// <param name=\"services\">The <see cref=\"global::Microsoft.Extensions.DependencyInjection.IServiceCollection\"/> to configure.</param>");
        sb.AppendLine("    /// <returns>The same <paramref name=\"services\"/> instance for fluent chaining.</returns>");
        sb.AppendLine("    public static global::Microsoft.Extensions.DependencyInjection.IServiceCollection AddGeneratedDomainPrimitivesModelBinding(this global::Microsoft.Extensions.DependencyInjection.IServiceCollection services)");
        sb.AppendLine("    {");
        sb.AppendLine("        global::Microsoft.Extensions.DependencyInjection.OptionsServiceCollectionExtensions.Configure<global::Microsoft.AspNetCore.Mvc.MvcOptions>(services, options =>");
        sb.AppendLine("        {");
        sb.AppendLine("            global::EricksonLopez.DomainPrimitives.AspNetCore.DomainPrimitivesMvcBuilderExtensions.AddDomainPrimitivesModelBinding(options);");
        sb.AppendLine("            options.ModelBinderProviders.Insert(0, new GeneratedDomainPrimitiveModelBinderProvider());");
        sb.AppendLine("        });");
        sb.AppendLine("        return services;");
        sb.AppendLine("    }");
        sb.AppendLine("}");

        return sb.ToString();
    }

    private static void Execute(ImmutableArray<PrimitiveInfo> primitives, SourceProductionContext context)
    {
        if (primitives.IsDefaultOrEmpty) return;
        var sourceText = GenerateSourceCode(primitives);
        context.AddSource("GeneratedDomainPrimitiveModelBinderProvider.g.cs", SourceText.From(sourceText, Encoding.UTF8));
    }
}


