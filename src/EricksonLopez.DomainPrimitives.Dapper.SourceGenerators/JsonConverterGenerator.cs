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

/// <summary>
/// Incremental source generator that emits System.Text.Json <c>JsonConverter&lt;T&gt;</c> classes
/// and <c>DomainPrimitivesJsonRegistration.RegisterAll(JsonSerializerOptions)</c> for convention-based
/// external strong identifiers that do not already declare an inline <c>[JsonConverter]</c> attribute.
/// </summary>
[Generator(LanguageNames.CSharp)]
internal sealed class JsonConverterGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var syntaxPrimitives = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (s, _) => s is StructDeclarationSyntax or RecordDeclarationSyntax,
                transform: static (ctx, _) => GetPrimitiveInfoFromSyntax(ctx))
            .Where(static m => m.HasValue)
            .Select(static (m, _) => m!.Value)
            .Collect()
            .Select(static (arr, _) => new EquatableSequence<PrimitiveInfo>(arr));

        var referencedPrimitives = context.CompilationProvider
            .Select(static (compilation, _) => new EquatableSequence<PrimitiveInfo>(GetReferencedAssemblyPrimitives(compilation)));

        var hasSystemTextJson = context.CompilationProvider
            .Select(static (compilation, _) => compilation.GetTypeByMetadataName("System.Text.Json.Serialization.JsonConverter") is not null);

        var combined = hasSystemTextJson
            .Combine(syntaxPrimitives)
            .Combine(referencedPrimitives);

        context.RegisterSourceOutput(combined, static (spc, source) =>
        {
            bool hasJson = source.Left.Left;
            if (!hasJson) return;

            var syntaxFound = source.Left.Right.Values;
            var referencedFound = source.Right.Values;

            var all = syntaxFound
                .Concat(referencedFound)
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

            if (DapperTypeHandlerGenerator.ShouldSkipReferencedAssembly(assemblySymbol))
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
            else if (member is INamedTypeSymbol typeSymbol && typeSymbol.IsValueType)
            {
                if (!DapperTypeHandlerGenerator.IsPubliclyAccessible(typeSymbol))
                    continue;

                var info = GetPrimitiveInfoFromSymbol(typeSymbol);
                if (info.HasValue)
                    results.Add(info.Value);
            }
        }
    }

    private static PrimitiveInfo? GetPrimitiveInfoFromSyntax(GeneratorSyntaxContext context)
    {
        var typeDecl = (TypeDeclarationSyntax)context.Node;
        var symbol = context.SemanticModel.GetDeclaredSymbol(typeDecl) as INamedTypeSymbol;
        if (symbol is null || !symbol.IsValueType) return null;
        return GetPrimitiveInfoFromSymbol(symbol);
    }

    internal static PrimitiveInfo? GetPrimitiveInfoFromSymbol(INamedTypeSymbol symbol)
    {
        if (!symbol.IsValueType) return null;

        // ADR-011: Skip types that already carry an inline [JsonConverter] emitted by DomainPrimitives.Generators.
        foreach (var attr in symbol.GetAttributes())
        {
            if (attr.AttributeClass?.Name == "JsonConverterAttribute" &&
                attr.AttributeClass.ContainingNamespace?.ToDisplayString() == "System.Text.Json.Serialization")
            {
                return null;
            }
        }

        // Priority 1: IEntityId<TSelf> or IEntityId
        var entityIdIface = symbol.AllInterfaces.FirstOrDefault(i =>
            i.Name == "IEntityId" && (i.TypeArguments.Length == 1 || i.TypeArguments.Length == 0));
        if (entityIdIface != null)
        {
            var valueProp = symbol.GetMembers("Value").OfType<IPropertySymbol>().FirstOrDefault();
            var backingTypeSymbol = valueProp?.Type;
            var backingType = valueProp != null
                ? valueProp.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)
                : "global::System.Guid";
            bool isResultReturning = DapperTypeHandlerGenerator.HasResultReturningCreate(symbol, backingTypeSymbol);
            return new PrimitiveInfo(
                symbol.ContainingNamespace.ToDisplayString(),
                symbol.Name,
                backingType,
                isSmartEnum: false,
                isResultReturning: isResultReturning);
        }

        // Priority 2: IStrongId<TSelf, TValue> or IStrongId<TSelf>
        var strongIdIface = symbol.AllInterfaces.FirstOrDefault(i =>
            i.Name == "IStrongId" && (i.TypeArguments.Length == 2 || i.TypeArguments.Length == 1));
        if (strongIdIface != null)
        {
            ITypeSymbol? backingTypeSymbol;
            string backingType;
            if (strongIdIface.TypeArguments.Length == 2)
            {
                backingTypeSymbol = strongIdIface.TypeArguments[1];
                backingType = backingTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            }
            else
            {
                var valueProp = symbol.GetMembers("Value").OfType<IPropertySymbol>().FirstOrDefault();
                backingTypeSymbol = valueProp?.Type;
                backingType = valueProp != null
                    ? valueProp.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)
                    : "global::System.Guid";
            }

            bool isResultReturning = DapperTypeHandlerGenerator.HasResultReturningCreate(symbol, backingTypeSymbol);
            return new PrimitiveInfo(
                symbol.ContainingNamespace.ToDisplayString(),
                symbol.Name,
                backingType,
                isSmartEnum: false,
                isResultReturning: isResultReturning);
        }

        // Priority 3: Convention -- *Id struct with Value property and static Create(TValue)
        if (symbol.Name.EndsWith("Id", StringComparison.Ordinal))
        {
            var valueProp = symbol.GetMembers("Value").OfType<IPropertySymbol>().FirstOrDefault();
            if (valueProp != null)
            {
                var backingType = valueProp.Type;
                var createMethod = symbol.GetMembers("Create").OfType<IMethodSymbol>()
                    .FirstOrDefault(m => m.IsStatic
                              && m.Parameters.Length == 1
                              && m.Parameters[0].Type.Equals(backingType, SymbolEqualityComparer.Default));
                if (createMethod == null) return null;

                bool isResultReturning = DapperTypeHandlerGenerator.IsResultType(createMethod.ReturnType);
                return new PrimitiveInfo(
                    symbol.ContainingNamespace.ToDisplayString(),
                    symbol.Name,
                    backingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                    isSmartEnum: false,
                    isResultReturning: isResultReturning);
            }
        }

        // Priority 4: Explicit [GenerateValueObjectHandler] on a single-column scalar Value Object
        if (DapperTypeHandlerGenerator.HasGenerateValueObjectHandlerAttribute(symbol) &&
            DapperTypeHandlerGenerator.TryGetSingleScalarValueObject(symbol, out var scalarBackingType, out bool scalarIsResult))
        {
            return new PrimitiveInfo(
                symbol.ContainingNamespace.ToDisplayString(),
                symbol.Name,
                scalarBackingType!.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                isSmartEnum: false,
                isResultReturning: scalarIsResult);
        }

        return null;
    }

    private static void Execute(
        ImmutableArray<PrimitiveInfo> primitives,
        SourceProductionContext context)
    {
        if (primitives.IsDefaultOrEmpty) return;

        var converterClasses = new List<string>();
        var distinctPrimitives = primitives
            .Distinct()
            .OrderBy(static p => p.Namespace, StringComparer.Ordinal)
            .ThenBy(static p => p.TypeName, StringComparer.Ordinal)
            .ToList();

        var seenTypeNames = new HashSet<string>(StringComparer.Ordinal);
        var seenFullNames = new HashSet<string>(StringComparer.Ordinal);

        foreach (var primitive in distinctPrimitives)
        {
            var fullName = $"{primitive.Namespace}.{primitive.TypeName}";
            if (!seenFullNames.Add(fullName))
                continue;

            var safeNamespace = DapperTypeHandlerGenerator.GetSafeNamespace(primitive.Namespace);

            var converterClassName = seenTypeNames.Add(primitive.TypeName)
                ? $"{primitive.TypeName}JsonConverter"
                : $"{safeNamespace}_{primitive.TypeName}JsonConverter";

            converterClasses.Add(converterClassName);

            var hintName = $"{safeNamespace}_{converterClassName}.g.cs";

            var code = GenerateJsonConverter(primitive, converterClassName);
            context.AddSource(hintName, SourceText.From(code, Encoding.UTF8));
        }

        var regCode = GenerateRegistration(converterClasses);
        context.AddSource("DomainPrimitivesJsonRegistration.g.cs", SourceText.From(regCode, Encoding.UTF8));
    }

    internal static string GenerateJsonConverter(PrimitiveInfo primitive, string? converterClassName = null)
    {
        converterClassName ??= $"{primitive.TypeName}JsonConverter";
        var fullyQualifiedTypeName = primitive.Namespace == "<global namespace>"
            ? $"global::{primitive.TypeName}"
            : $"global::{primitive.Namespace}.{primitive.TypeName}";

        var backingWithoutGlobal = primitive.BackingType.Replace("global::", "");
        var sb = new StringBuilder();

        sb.AppendLine("// <auto-generated />");
        sb.AppendLine("#nullable enable");
        sb.AppendLine();
        sb.AppendLine("namespace EricksonLopez.DomainPrimitives.Dapper.Generated;");
        sb.AppendLine();
        sb.AppendLine("[global::System.CodeDom.Compiler.GeneratedCode(\"EricksonLopez.DomainPrimitives.Dapper.SourceGenerators\", \"4.0.0\")]");
        sb.AppendLine("[global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]");
        sb.AppendLine($"internal sealed class {converterClassName} : global::System.Text.Json.Serialization.JsonConverter<{fullyQualifiedTypeName}>");
        sb.AppendLine("{");

        sb.AppendLine($"    public override {fullyQualifiedTypeName} Read(ref global::System.Text.Json.Utf8JsonReader reader, global::System.Type typeToConvert, global::System.Text.Json.JsonSerializerOptions options)");
        sb.AppendLine("    {");

        string factoryMethod = primitive.IsSmartEnum ? "FromValue" : "Create";

        if (backingWithoutGlobal is "Guid" or "System.Guid")
        {
            sb.AppendLine($"        if (reader.TokenType == global::System.Text.Json.JsonTokenType.Null) throw new global::System.Text.Json.JsonException(\"Cannot deserialize null as {primitive.TypeName}.\");");
            EmitReadReturn(sb, primitive, fullyQualifiedTypeName, factoryMethod, "reader.GetGuid()");
        }
        else if (backingWithoutGlobal is "string" or "System.String")
        {
            sb.AppendLine($"        if (reader.TokenType == global::System.Text.Json.JsonTokenType.Null) throw new global::System.Text.Json.JsonException(\"Cannot deserialize null as {primitive.TypeName}.\");");
            sb.AppendLine("        var rawStr = reader.GetString() ?? string.Empty;");
            sb.AppendLine($"        if (rawStr.Length > 4096) throw new global::System.Text.Json.JsonException(\"{primitive.TypeName} exceeds 4096-character security limit.\");");
            EmitReadReturn(sb, primitive, fullyQualifiedTypeName, factoryMethod, "rawStr");
        }
        else if (backingWithoutGlobal is "int" or "Int32" or "System.Int32")
        {
            EmitReadReturn(sb, primitive, fullyQualifiedTypeName, factoryMethod, "reader.GetInt32()");
        }
        else if (backingWithoutGlobal is "long" or "Int64" or "System.Int64")
        {
            EmitReadReturn(sb, primitive, fullyQualifiedTypeName, factoryMethod, "reader.GetInt64()");
        }
        else if (backingWithoutGlobal is "short" or "Int16" or "System.Int16")
        {
            EmitReadReturn(sb, primitive, fullyQualifiedTypeName, factoryMethod, "reader.GetInt16()");
        }
        else if (backingWithoutGlobal is "ushort" or "UInt16" or "System.UInt16")
        {
            EmitReadReturn(sb, primitive, fullyQualifiedTypeName, factoryMethod, "reader.GetUInt16()");
        }
        else if (backingWithoutGlobal is "uint" or "UInt32" or "System.UInt32")
        {
            EmitReadReturn(sb, primitive, fullyQualifiedTypeName, factoryMethod, "reader.GetUInt32()");
        }
        else if (backingWithoutGlobal is "ulong" or "UInt64" or "System.UInt64")
        {
            EmitReadReturn(sb, primitive, fullyQualifiedTypeName, factoryMethod, "reader.GetUInt64()");
        }
        else if (backingWithoutGlobal is "byte" or "Byte" or "System.Byte")
        {
            EmitReadReturn(sb, primitive, fullyQualifiedTypeName, factoryMethod, "reader.GetByte()");
        }
        else if (backingWithoutGlobal is "sbyte" or "SByte" or "System.SByte")
        {
            EmitReadReturn(sb, primitive, fullyQualifiedTypeName, factoryMethod, "reader.GetSByte()");
        }
        else if (backingWithoutGlobal is "double" or "Double" or "System.Double")
        {
            EmitReadReturn(sb, primitive, fullyQualifiedTypeName, factoryMethod, "reader.GetDouble()");
        }
        else if (backingWithoutGlobal is "float" or "Single" or "System.Single")
        {
            EmitReadReturn(sb, primitive, fullyQualifiedTypeName, factoryMethod, "reader.GetSingle()");
        }
        else if (backingWithoutGlobal is "decimal" or "Decimal" or "System.Decimal")
        {
            EmitReadReturn(sb, primitive, fullyQualifiedTypeName, factoryMethod, "reader.GetDecimal()");
        }
        else if (backingWithoutGlobal is "bool" or "Boolean" or "System.Boolean")
        {
            EmitReadReturn(sb, primitive, fullyQualifiedTypeName, factoryMethod, "reader.GetBoolean()");
        }
        else if (backingWithoutGlobal is "System.DateOnly" or "DateOnly")
        {
            sb.AppendLine($"        var s = reader.GetString() ?? throw new global::System.Text.Json.JsonException(\"Cannot deserialize null as {primitive.TypeName}.\");");
            EmitReadReturn(sb, primitive, fullyQualifiedTypeName, factoryMethod, "global::System.DateOnly.Parse(s, global::System.Globalization.CultureInfo.InvariantCulture)");
        }
        else if (backingWithoutGlobal is "System.TimeOnly" or "TimeOnly")
        {
            sb.AppendLine($"        var s = reader.GetString() ?? throw new global::System.Text.Json.JsonException(\"Cannot deserialize null as {primitive.TypeName}.\");");
            EmitReadReturn(sb, primitive, fullyQualifiedTypeName, factoryMethod, "global::System.TimeOnly.Parse(s, global::System.Globalization.CultureInfo.InvariantCulture)");
        }
        else if (backingWithoutGlobal is "System.DateTimeOffset" or "DateTimeOffset")
        {
            EmitReadReturn(sb, primitive, fullyQualifiedTypeName, factoryMethod, "reader.GetDateTimeOffset()");
        }
        else if (backingWithoutGlobal is "System.DateTime" or "DateTime")
        {
            EmitReadReturn(sb, primitive, fullyQualifiedTypeName, factoryMethod, "reader.GetDateTime()");
        }
        else
        {
            sb.AppendLine($"        throw new global::System.Text.Json.JsonException(\"JsonConverter for {primitive.TypeName} does not support backing type {primitive.BackingType}.\");");
        }

        sb.AppendLine("    }");
        sb.AppendLine();

        sb.AppendLine($"    public override void Write(global::System.Text.Json.Utf8JsonWriter writer, {fullyQualifiedTypeName} value, global::System.Text.Json.JsonSerializerOptions options)");
        sb.AppendLine("    {");
        sb.AppendLine($"        if (global::System.Collections.Generic.EqualityComparer<{fullyQualifiedTypeName}>.Default.Equals(value, default))");
        sb.AppendLine("        {");
        sb.AppendLine("            writer.WriteNullValue();");
        sb.AppendLine("            return;");
        sb.AppendLine("        }");

        if (backingWithoutGlobal is "Guid" or "System.Guid" or "string" or "System.String")
        {
            sb.AppendLine("        writer.WriteStringValue(value.Value);");
        }
        else if (backingWithoutGlobal is "int" or "Int32" or "System.Int32"
                                       or "long" or "Int64" or "System.Int64"
                                       or "short" or "Int16" or "System.Int16"
                                       or "ushort" or "UInt16" or "System.UInt16"
                                       or "uint" or "UInt32" or "System.UInt32"
                                       or "ulong" or "UInt64" or "System.UInt64"
                                       or "byte" or "Byte" or "System.Byte"
                                       or "sbyte" or "SByte" or "System.SByte"
                                       or "double" or "Double" or "System.Double"
                                       or "float" or "Single" or "System.Single"
                                       or "decimal" or "Decimal" or "System.Decimal")
        {
            sb.AppendLine("        writer.WriteNumberValue(value.Value);");
        }
        else if (backingWithoutGlobal is "bool" or "Boolean" or "System.Boolean")
        {
            sb.AppendLine("        writer.WriteBooleanValue(value.Value);");
        }
        else if (backingWithoutGlobal is "System.DateOnly" or "DateOnly" or "System.TimeOnly" or "TimeOnly")
        {
            sb.AppendLine("        writer.WriteStringValue(value.Value.ToString(\"O\", global::System.Globalization.CultureInfo.InvariantCulture));");
        }
        else if (backingWithoutGlobal is "System.DateTimeOffset" or "DateTimeOffset")
        {
            sb.AppendLine("        writer.WriteStringValue(value.Value);");
        }
        else if (backingWithoutGlobal is "System.DateTime" or "DateTime")
        {
            sb.AppendLine("        writer.WriteStringValue(value.Value);");
        }
        else
        {
            sb.AppendLine($"        throw new global::System.Text.Json.JsonException(\"JsonConverter for {primitive.TypeName} does not support backing type {primitive.BackingType}.\");");
        }

        sb.AppendLine("    }");
        sb.AppendLine("}");

        return sb.ToString();
    }

    private static void EmitReadReturn(
        StringBuilder sb,
        PrimitiveInfo primitive,
        string fullyQualifiedTypeName,
        string factoryMethod,
        string rawExpr)
    {
        if (primitive.IsResultReturning)
        {
            sb.AppendLine($"        var result = {fullyQualifiedTypeName}.{factoryMethod}({rawExpr});");
            sb.AppendLine($"        return result.IsFailure ? throw new global::System.Text.Json.JsonException($\"Invalid {primitive.TypeName}: {{result.Error.Description}}\") : result.Value;");
        }
        else
        {
            sb.AppendLine($"        return {fullyQualifiedTypeName}.{factoryMethod}({rawExpr});");
        }
    }

    internal static string GenerateRegistration(IReadOnlyList<string> converterClasses)
    {
        var sb = new StringBuilder();
        sb.AppendLine("// <auto-generated />");
        sb.AppendLine("#nullable enable");
        sb.AppendLine();
        sb.AppendLine("namespace EricksonLopez.DomainPrimitives.Dapper.Generated;");
        sb.AppendLine();
        sb.AppendLine("/// <summary>");
        sb.AppendLine("/// Provides thread-safe registration for all source-generated <c>System.Text.Json</c> converters for convention-based domain primitives.");
        sb.AppendLine("/// </summary>");
        sb.AppendLine("[global::System.CodeDom.Compiler.GeneratedCode(\"EricksonLopez.DomainPrimitives.Dapper.SourceGenerators\", \"4.0.0\")]");
        sb.AppendLine("[global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]");
        sb.AppendLine("public static class DomainPrimitivesJsonRegistration");
        sb.AppendLine("{");
        sb.AppendLine("    private static readonly global::System.Runtime.CompilerServices.ConditionalWeakTable<global::System.Text.Json.JsonSerializerOptions, object> _registeredOptions = new();");
        sb.AppendLine("    private static readonly object _sentinel = new object();");
        sb.AppendLine("    private static readonly object _lock = new object();");
        sb.AppendLine();
        sb.AppendLine("    /// <summary>");
        sb.AppendLine("    /// Registers all generated <see cref=\"global::System.Text.Json.Serialization.JsonConverter\"/> instances into <paramref name=\"options\"/>.");
        sb.AppendLine("    /// Calling this method multiple times for the same <paramref name=\"options\"/> instance is safe and idempotent.");
        sb.AppendLine("    /// </summary>");
        sb.AppendLine("    /// <param name=\"options\">The <see cref=\"global::System.Text.Json.JsonSerializerOptions\"/> instance to configure.</param>");
        sb.AppendLine("    /// <exception cref=\"global::System.ArgumentNullException\"><paramref name=\"options\"/> is <see langword=\"null\"/>.</exception>");
        sb.AppendLine("    public static void RegisterAll(global::System.Text.Json.JsonSerializerOptions options)");
        sb.AppendLine("    {");
        sb.AppendLine("        global::System.ArgumentNullException.ThrowIfNull(options);");
        sb.AppendLine("        if (_registeredOptions.TryGetValue(options, out _)) return;");
        sb.AppendLine("        lock (_lock)");
        sb.AppendLine("        {");
        sb.AppendLine("            if (_registeredOptions.TryGetValue(options, out _)) return;");
        foreach (var converter in converterClasses)
        {
            sb.AppendLine($"            options.Converters.Add(new {converter}());");
        }
        sb.AppendLine("            _registeredOptions.Add(options, _sentinel);");
        sb.AppendLine("        }");
        sb.AppendLine("    }");
        sb.AppendLine("}");

        return sb.ToString();
    }
}
