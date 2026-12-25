// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text;
using EricksonLopez.DomainPrimitives.Internal;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace EricksonLopez.DomainPrimitives.OpenApi.SourceGenerators;

[Generator(LanguageNames.CSharp)]
internal sealed class OpenApiSchemaFilterGenerator : IIncrementalGenerator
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

        var hasNativeOpenApi = context.CompilationProvider
            .Select(static (compilation, _) =>
                compilation.GetTypeByMetadataName("Microsoft.AspNetCore.OpenApi.IOpenApiSchemaTransformer") is not null &&
                compilation.GetTypeByMetadataName("Microsoft.OpenApi.Models.OpenApiSchema") is not null);

        var combined = hasNativeOpenApi
            .Combine(syntaxPrimitives)
            .Combine(referencedPrimitives);

        context.RegisterSourceOutput(combined,
            static (spc, source) =>
            {
                bool emitTransformer = source.Left.Left;
                var all = source.Left.Right.Values
                    .Concat(source.Right.Values)
                    .Distinct()
                    .ToImmutableArray();
                Execute(all, emitTransformer, spc);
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
        return name is not "OpenApiAttribute"
            and not "DapperAttribute"
            and not "EFCoreAttribute"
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

        return GetPrimitiveInfoFromSymbol(symbol);
    }

    internal static PrimitiveInfo? GetPrimitiveInfoFromSymbol(INamedTypeSymbol symbol)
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

        var attrClass = primitiveAttr.AttributeClass!;
        var name = attrClass.Name;

        bool isSmartEnum = false;
        bool isLongSmartEnum = false;
        string openApiType = "string";
        string openApiFormat = "";
        int? minLength = null;
        int? maxLength = null;
        string? pattern = null;
        double? minimum = null;
        double? maximum = null;

        if (name == "NumericPrimitiveAttribute")
        {
            openApiType = "number";
            if (attrClass.IsGenericType)
            {
                var argName = attrClass.TypeArguments[0].Name;
                if (argName is "Int32" or "Int16" or "Byte" or "SByte" or "UInt16" or "UInt32")
                {
                    openApiType = "integer";
                }
                else if (argName is "Int64" or "UInt64")
                {
                    openApiType = "integer";
                    openApiFormat = "int64";
                }
                else if (argName == "Single")
                {
                    openApiFormat = "float";
                }
                else if (argName == "Double")
                {
                    openApiFormat = "double";
                }
            }
        }
        else if (name == "DatePrimitiveAttribute")
        {
            openApiType = "string";
            openApiFormat = "date";
            var kindArg = primitiveAttr.NamedArguments.FirstOrDefault(static kvp => kvp.Key == "Kind").Value;
            if (!kindArg.IsNull && kindArg.Value is int kindInt)
            {
                openApiFormat = kindInt switch
                {
                    1 or 2 => "date-time",
                    3 => "time",
                    _ => "date"
                };
            }
        }
        else if (name == "StrongIdAttribute")
        {
            if (attrClass.IsGenericType)
            {
                var argName = attrClass.TypeArguments[0].Name;
                if (argName == "Guid")
                {
                    openApiType = "string";
                    openApiFormat = "uuid";
                }
                else if (argName == "Int32")
                {
                    openApiType = "integer";
                }
                else if (argName == "Int64")
                {
                    openApiType = "integer";
                    openApiFormat = "int64";
                }
            }
        }
        else if (name == "SmartEnumAttribute")
        {
            isSmartEnum = true;
            if (attrClass.IsGenericType)
            {
                var argName = attrClass.TypeArguments[0].Name;
                if (argName == "Int64")
                {
                    openApiType = "integer";
                    openApiFormat = "int64";
                    isLongSmartEnum = true;
                }
                else if (argName is "Int32" or "Int16" or "Byte")
                {
                    openApiType = "integer";
                }
                else
                {
                    openApiType = "string";
                }
            }
            else
            {
                openApiType = "integer";
            }
        }
        else if (GeneratorSharedCatalog.TryGetShortcutMetadata(name, out var shortcut))
        {
            minLength = shortcut.MinLength;
            maxLength = shortcut.ExactLength ?? shortcut.MaxLength;
            pattern = shortcut.Pattern;
            minimum = shortcut.RangeMin;
            maximum = shortcut.RangeMax;

            switch (shortcut.BackingType)
            {
                case "int":
                    openApiType = "integer";
                    break;
                case "double":
                    openApiType = "number";
                    openApiFormat = "double";
                    break;
                case "decimal":
                    openApiType = "number";
                    if (name is "MoneyAttribute" or "PriceAttribute")
                        openApiFormat = "double";
                    break;
                case "global::System.DateOnly":
                    openApiType = "string";
                    openApiFormat = "date";
                    break;
                case "global::System.TimeOnly":
                    openApiType = "string";
                    openApiFormat = "time";
                    break;
                default:
                    openApiType = "string";
                    if (name == "EmailAttribute") openApiFormat = "email";
                    else if (name == "UrlAttribute") openApiFormat = "uri";
                    break;
            }
        }

        foreach (var attr in attributes)
        {
            var attrName = attr.AttributeClass?.Name;
            if (attrName == "MinLengthAttribute" && attr.ConstructorArguments.Length > 0 && attr.ConstructorArguments[0].Value is int minL)
            {
                minLength = minL;
            }
            else if (attrName == "MaxLengthAttribute" && attr.ConstructorArguments.Length > 0 && attr.ConstructorArguments[0].Value is int maxL)
            {
                maxLength = maxL;
            }
            else if (attrName == "LengthAttribute" && attr.ConstructorArguments.Length >= 2 &&
                     attr.ConstructorArguments[0].Value is int lMin && attr.ConstructorArguments[1].Value is int lMax)
            {
                minLength = lMin;
                maxLength = lMax;
            }
            else if (attrName == "ExactLengthAttribute" && attr.ConstructorArguments.Length > 0 && attr.ConstructorArguments[0].Value is int exact)
            {
                minLength = exact;
                maxLength = exact;
            }
            else if (attrName == "RegexAttribute" && attr.ConstructorArguments.Length > 0 && attr.ConstructorArguments[0].Value is string regexPat)
            {
                pattern = regexPat;
            }
            else if (attrName == "PrimitiveRangeAttribute" && attr.ConstructorArguments.Length >= 2)
            {
                if (TryConvertToDouble(attr.ConstructorArguments[0].Value, out var rMin))
                    minimum = rMin;
                if (TryConvertToDouble(attr.ConstructorArguments[1].Value, out var rMax))
                    maximum = rMax;
            }
        }

        string containingPrefix = BuildContainingTypePrefix(symbol);

        return new PrimitiveInfo(
            symbol.ContainingNamespace.ToDisplayString(),
            symbol.Name,
            openApiType,
            openApiFormat,
            isSmartEnum,
            isLongSmartEnum,
            minLength,
            maxLength,
            pattern,
            minimum,
            maximum,
            containingPrefix);
    }

    private static bool TryConvertToDouble(object? raw, out double result)
    {
        if (raw is double d) { result = d; return true; }
        if (raw is int i) { result = i; return true; }
        if (raw is long l) { result = l; return true; }
        if (raw is float f) { result = f; return true; }
        if (raw is decimal m) { result = (double)m; return true; }
        if (raw is string s && double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
        {
            result = parsed;
            return true;
        }
        result = 0;
        return false;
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

    private static void Execute(ImmutableArray<PrimitiveInfo> primitives, bool emitNativeTransformer, SourceProductionContext context)
    {
        if (primitives.IsDefaultOrEmpty) return;

        var source = GenerateSchemaFilterSource(primitives);
        context.AddSource("DomainPrimitivesSchemaFilter.g.cs", SourceText.From(source, Encoding.UTF8));

        if (emitNativeTransformer)
        {
            var transformerSource = GenerateOpenApiTransformerSource(primitives);
            context.AddSource("DomainPrimitivesOpenApiSchemaTransformer.g.cs", SourceText.From(transformerSource, Encoding.UTF8));
        }
    }

    internal static string GenerateSchemaFilterSource(IEnumerable<PrimitiveInfo> primitives)
    {
        var sb = new StringBuilder();
        sb.AppendLine("// <auto-generated />");
        sb.AppendLine("#nullable enable");
        sb.AppendLine();
        sb.AppendLine("namespace EricksonLopez.DomainPrimitives.OpenApi.Generated;");
        sb.AppendLine();
        sb.AppendLine("/// <summary>");
        sb.AppendLine("/// Maps domain primitives to their OpenAPI schema types, lengths, patterns, bounds, and enum values without reflection.");
        sb.AppendLine("/// </summary>");
        sb.AppendLine("[global::System.CodeDom.Compiler.GeneratedCode(\"EricksonLopez.DomainPrimitives.OpenApi.SourceGenerators\", \"4.0.0\")]");
        sb.AppendLine("[global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]");
        sb.AppendLine("public class DomainPrimitivesSchemaFilter : global::Swashbuckle.AspNetCore.SwaggerGen.ISchemaFilter");
        sb.AppendLine("{");
        sb.AppendLine("    private readonly global::System.Collections.Generic.Dictionary<global::System.Type, global::System.Action<global::Microsoft.OpenApi.Models.OpenApiSchema>> _schemaConfigs = new()");
        sb.AppendLine("    {");

        AppendSchemaDictionaryEntries(sb, primitives);

        sb.AppendLine("    };");
        sb.AppendLine();
        sb.AppendLine("    /// <summary>");
        sb.AppendLine("    /// Applies domain primitive schema metadata to <paramref name=\"schema\"/> for the target CLR type.");
        sb.AppendLine("    /// </summary>");
        sb.AppendLine("    /// <param name=\"schema\">The <see cref=\"global::Microsoft.OpenApi.Models.OpenApiSchema\"/> to configure.</param>");
        sb.AppendLine("    /// <param name=\"context\">The Swashbuckle <see cref=\"global::Swashbuckle.AspNetCore.SwaggerGen.SchemaFilterContext\"/> providing the target CLR type.</param>");
        sb.AppendLine("    public void Apply(global::Microsoft.OpenApi.Models.OpenApiSchema schema, global::Swashbuckle.AspNetCore.SwaggerGen.SchemaFilterContext context)");
        sb.AppendLine("    {");
        sb.AppendLine("        var targetType = global::System.Nullable.GetUnderlyingType(context.Type) ?? context.Type;");
        sb.AppendLine("        if (_schemaConfigs.TryGetValue(targetType, out var configAction))");
        sb.AppendLine("        {");
        sb.AppendLine("            schema.Properties?.Clear();");
        sb.AppendLine("            schema.Required?.Clear();");
        sb.AppendLine("            configAction(schema);");
        sb.AppendLine("        }");
        sb.AppendLine("    }");
        sb.AppendLine("}");

        return sb.ToString();
    }

    internal static string GenerateOpenApiTransformerSource(IEnumerable<PrimitiveInfo> primitives)
    {
        var sb = new StringBuilder();
        sb.AppendLine("// <auto-generated />");
        sb.AppendLine("#nullable enable");
        sb.AppendLine();
        sb.AppendLine("namespace EricksonLopez.DomainPrimitives.OpenApi.Generated;");
        sb.AppendLine();
        sb.AppendLine("/// <summary>");
        sb.AppendLine("/// Transforms OpenAPI schemas for domain primitives using the native <c>Microsoft.AspNetCore.OpenApi</c> pipeline.");
        sb.AppendLine("/// </summary>");
        sb.AppendLine("[global::System.CodeDom.Compiler.GeneratedCode(\"EricksonLopez.DomainPrimitives.OpenApi.SourceGenerators\", \"4.0.0\")]");
        sb.AppendLine("[global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]");
        sb.AppendLine("public sealed class DomainPrimitivesOpenApiSchemaTransformer : global::Microsoft.AspNetCore.OpenApi.IOpenApiSchemaTransformer");
        sb.AppendLine("{");
        sb.AppendLine("    private readonly global::System.Collections.Generic.Dictionary<global::System.Type, global::System.Action<global::Microsoft.OpenApi.Models.OpenApiSchema>> _schemaConfigs = new()");
        sb.AppendLine("    {");

        AppendSchemaDictionaryEntries(sb, primitives);

        sb.AppendLine("    };");
        sb.AppendLine();
        sb.AppendLine("    /// <summary>");
        sb.AppendLine("    /// Transforms <paramref name=\"schema\"/> to reflect the domain primitive schema constraints of the target CLR type.");
        sb.AppendLine("    /// </summary>");
        sb.AppendLine("    /// <param name=\"schema\">The <see cref=\"global::Microsoft.OpenApi.Models.OpenApiSchema\"/> to configure.</param>");
        sb.AppendLine("    /// <param name=\"context\">The <see cref=\"global::Microsoft.AspNetCore.OpenApi.OpenApiSchemaTransformerContext\"/> providing JSON type metadata.</param>");
        sb.AppendLine("    /// <param name=\"cancellationToken\">A cancellation token accepted to satisfy the transformer contract; not observed by this synchronous in-memory implementation.</param>");
        sb.AppendLine("    /// <returns>A completed <see cref=\"global::System.Threading.Tasks.Task\"/> representing the synchronous schema transformation.</returns>");
        sb.AppendLine("    public global::System.Threading.Tasks.Task TransformAsync(global::Microsoft.OpenApi.Models.OpenApiSchema schema, global::Microsoft.AspNetCore.OpenApi.OpenApiSchemaTransformerContext context, global::System.Threading.CancellationToken cancellationToken)");
        sb.AppendLine("    {");
        sb.AppendLine("        var clrType = context.JsonTypeInfo.Type;");
        sb.AppendLine("        var targetType = global::System.Nullable.GetUnderlyingType(clrType) ?? clrType;");
        sb.AppendLine("        if (_schemaConfigs.TryGetValue(targetType, out var configAction))");
        sb.AppendLine("        {");
        sb.AppendLine("            schema.Properties?.Clear();");
        sb.AppendLine("            schema.Required?.Clear();");
        sb.AppendLine("            configAction(schema);");
        sb.AppendLine("        }");
        sb.AppendLine("        return global::System.Threading.Tasks.Task.CompletedTask;");
        sb.AppendLine("    }");
        sb.AppendLine("}");

        return sb.ToString();
    }

    private static void AppendSchemaDictionaryEntries(StringBuilder sb, IEnumerable<PrimitiveInfo> primitives)
    {
        var seenTypes = new HashSet<string>(StringComparer.Ordinal);
        foreach (var primitive in primitives.Distinct())
        {
            string fqdn = primitive.QualifiedTypeName;
            if (!seenTypes.Add(fqdn))
                continue;

            string globalFqdn = $"global::{fqdn}";
            sb.AppendLine($"        {{ typeof({globalFqdn}), schema =>");
            sb.AppendLine("            {");
            sb.AppendLine($"                schema.Type = \"{primitive.OpenApiType}\";");
            if (!string.IsNullOrEmpty(primitive.OpenApiFormat))
            {
                sb.AppendLine($"                schema.Format = \"{primitive.OpenApiFormat}\";");
            }
            if (primitive.MinLength.HasValue)
            {
                sb.AppendLine($"                schema.MinLength = {primitive.MinLength.Value};");
            }
            if (primitive.MaxLength.HasValue)
            {
                sb.AppendLine($"                schema.MaxLength = {primitive.MaxLength.Value};");
            }
            if (!string.IsNullOrEmpty(primitive.Pattern))
            {
                sb.AppendLine($"                schema.Pattern = {SymbolDisplay.FormatLiteral(primitive.Pattern!, quote: true)};");
            }
            if (primitive.Minimum.HasValue)
            {
                sb.AppendLine($"                schema.Minimum = {primitive.Minimum.Value.ToString("G", CultureInfo.InvariantCulture)}m;");
            }
            if (primitive.Maximum.HasValue)
            {
                sb.AppendLine($"                schema.Maximum = {primitive.Maximum.Value.ToString("G", CultureInfo.InvariantCulture)}m;");
            }
            if (primitive.IsSmartEnum)
            {
                sb.AppendLine("                schema.Enum = new global::System.Collections.Generic.List<global::Microsoft.OpenApi.Any.IOpenApiAny>();");
                sb.AppendLine($"                foreach (var item in {globalFqdn}.All)");
                sb.AppendLine("                {");
                if (primitive.IsLongSmartEnum)
                {
                    sb.AppendLine("                    schema.Enum.Add(new global::Microsoft.OpenApi.Any.OpenApiLong((long)global::System.Convert.ChangeType(item.Value, typeof(long), global::System.Globalization.CultureInfo.InvariantCulture)));");
                }
                else if (primitive.OpenApiType == "integer")
                {
                    sb.AppendLine("                    schema.Enum.Add(new global::Microsoft.OpenApi.Any.OpenApiInteger((int)global::System.Convert.ChangeType(item.Value, typeof(int), global::System.Globalization.CultureInfo.InvariantCulture)));");
                }
                else
                {
                    sb.AppendLine("                    schema.Enum.Add(new global::Microsoft.OpenApi.Any.OpenApiString(item.Value?.ToString() ?? item.Name));");
                }
                sb.AppendLine("                }");
            }
            sb.AppendLine("            }");
            sb.AppendLine("        },");
        }
    }
}


