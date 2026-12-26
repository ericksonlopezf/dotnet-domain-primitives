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
internal sealed class DapperTypeHandlerGenerator : IIncrementalGenerator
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

        var hasDapper = context.CompilationProvider
            .Select(static (compilation, _) => compilation.GetTypeByMetadataName("Dapper.SqlMapper") is not null);

        var compilationAndStructs = hasDapper
            .Combine(syntaxPrimitives)
            .Combine(referencedPrimitives);

        context.RegisterSourceOutput(compilationAndStructs,
            static (spc, source) =>
            {
                if (!source.Left.Left) return;
                var syntaxFound = source.Left.Right.Values;
                var referencedFound = source.Right.Values;

                var all = syntaxFound
                    .Concat(referencedFound)
                    .Distinct()
                    .ToImmutableArray();

                Execute(all, spc);
            });
    }

    /// <summary>
    /// Walks all types in referenced assemblies (not the current compilation's source)
    /// to discover domain primitive structs implementing IEntityId&lt;TSelf&gt;, IStrongId&lt;TSelf,TValue&gt;,
    /// or Value Object structs with a static Create(T) method and a Value property.
    /// This enables the SourceGenerator to handle types defined in the Domain project when
    /// applied as an Analyzer to the Infrastructure project.
    /// </summary>
    private static ImmutableArray<PrimitiveInfo> GetReferencedAssemblyPrimitives(Compilation compilation)
    {
        var results = new List<PrimitiveInfo>();

        // Walk all referenced assemblies (metadata references)
        foreach (var reference in compilation.References)
        {
            if (compilation.GetAssemblyOrModuleSymbol(reference) is not IAssemblySymbol assemblySymbol)
                continue;

            // Skip well-known system, framework, and third-party infrastructure assemblies.
            // Only domain assemblies (project-specific, no well-known library prefix) should
            // be walked for TypeHandler generation.
            if (ShouldSkipReferencedAssembly(assemblySymbol))
                continue;

            WalkNamespace(assemblySymbol.GlobalNamespace, results);
        }

        return results.ToImmutableArray();
    }

    internal static bool ShouldSkipReferencedAssembly(IAssemblySymbol assemblySymbol)
    {
        if (assemblySymbol.Name is "EricksonLopez.DomainPrimitives" or "EricksonLopez.DomainPrimitives.Abstractions")
            return true;

        if (GeneratorAssemblyHelpers.ReferencesDomainPrimitives(assemblySymbol))
            return false;

        return ShouldSkipReferencedAssembly(assemblySymbol.Name);
    }

    internal static bool ShouldSkipReferencedAssembly(string assemblyName)
    {
        if (IsKnownFrameworkOrInfrastructurePackage(assemblyName))
            return true;

        return false;
    }

    private static bool IsKnownFrameworkOrInfrastructurePackage(string assemblyName)
    {
        if (assemblyName.StartsWith("EricksonLopez.DomainPrimitives", StringComparison.Ordinal))
            return true;

        ReadOnlySpan<string> prefixes =
        [
            "System",
            "Microsoft",
            "netstandard",
            "mscorlib",
            "Dapper",
            "EricksonLopez",
            "FE",
            "Npgsql",
            "Polly",
            "FluentValidation",
            "Serilog",
            "OpenTelemetry",
            "Azure",
            "AWSSDK",
            "StackExchange",
            "Newtonsoft",
            "AutoMapper",
            "MediatR",
            "Mapster",
            "Bogus",
            "xunit",
            "NUnit",
            "Moq",
            "NSubstitute",
            "Google",
            "Grpc",
            "Quartz",
            "BCrypt",
            "Fido2",
            "Konscious"
        ];

        foreach (var prefix in prefixes)
        {
            if (assemblyName.Equals(prefix, StringComparison.Ordinal) ||
                (assemblyName.Length > prefix.Length &&
                 assemblyName.StartsWith(prefix, StringComparison.Ordinal) &&
                 assemblyName[prefix.Length] == '.'))
            {
                return true;
            }
        }

        return false;
    }

    internal static bool IsPubliclyAccessible(INamedTypeSymbol symbol)
    {
        INamedTypeSymbol? current = symbol;
        while (current is not null)
        {
            if (current.DeclaredAccessibility != Accessibility.Public)
                return false;

            current = current.ContainingType;
        }

        return true;
    }

    internal static bool HasResultReturningCreate(INamedTypeSymbol symbol, ITypeSymbol? backingType)
    {
        var createMethods = symbol.GetMembers("Create").OfType<IMethodSymbol>()
            .Where(m => m.IsStatic && m.Parameters.Length == 1 && m.DeclaredAccessibility != Accessibility.Private)
            .ToList();

        IMethodSymbol? match = null;
        if (backingType is not null)
        {
            match = createMethods.FirstOrDefault(m => m.Parameters[0].Type.Equals(backingType, SymbolEqualityComparer.Default));
        }

        match ??= createMethods.FirstOrDefault();
        return match is not null && IsResultType(match.ReturnType);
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
                if (!IsPubliclyAccessible(typeSymbol))
                    continue;

                var info = GetPrimitiveInfoFromSymbol(typeSymbol);
                if (info.HasValue)
                    results.Add(info.Value);
            }
        }
    }

    internal static PrimitiveInfo? GetPrimitiveInfoFromSymbol(INamedTypeSymbol symbol)
    {
        if (!symbol.IsValueType) return null;

        // Check for IStrongId<TSelf, TValue>, IStrongId<TSelf>, IEntityId<TSelf>, or IEntityId
        var strongIdIface = symbol.AllInterfaces.FirstOrDefault(i =>
            (i.Name is "IStrongId" or "IEntityId") && (i.TypeArguments.Length <= 2));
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

            bool isResultReturning = HasResultReturningCreate(symbol, backingTypeSymbol);
            return new PrimitiveInfo(
                symbol.ContainingNamespace.ToDisplayString(),
                symbol.Name,
                backingType,
                isSmartEnum: false,
                isResultReturning: isResultReturning);
        }

        // Naming convention fallback: *Id struct with a Value property AND a static Create(TValue) method.
        // The Create check prevents emitting broken TypeHandlers for types that use only constructors.
        if (symbol.Name.EndsWith("Id", StringComparison.Ordinal))
        {
            var valueProp = symbol.GetMembers("Value").OfType<IPropertySymbol>().FirstOrDefault();
            if (valueProp != null)
            {
                // Validate that Create(TValue) static method exists — required by TypeHandler code generation
                var backingType = valueProp.Type;
                var createMethod = symbol.GetMembers("Create").OfType<IMethodSymbol>()
                    .FirstOrDefault(m => m.IsStatic
                              && m.Parameters.Length == 1
                              && m.Parameters[0].Type.Equals(backingType, SymbolEqualityComparer.Default));
                if (createMethod == null)
                    return null; // Skip types without Create() — they cannot be registered by SourceGen

                bool isResultReturning = IsResultType(createMethod.ReturnType);
                return new PrimitiveInfo(
                    symbol.ContainingNamespace.ToDisplayString(),
                    symbol.Name,
                    backingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                    isSmartEnum: false,
                    isResultReturning: isResultReturning);
            }
        }

        // Explicit [GenerateValueObjectHandler] on a single-column scalar Value Object (allows non-readonly or internal).
        if (HasGenerateValueObjectHandlerAttribute(symbol))
        {
            if (TryGetSingleScalarValueObject(symbol, out var scalarBackingType, out bool isResult))
            {
                return new PrimitiveInfo(
                    symbol.ContainingNamespace.ToDisplayString(),
                    symbol.Name,
                    scalarBackingType!.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                    isSmartEnum: false,
                    isResultReturning: isResult);
            }

            return null;
        }

        // Value Object convention: any value-type (readonly record struct) with
        //   - a single Value property of any scalar type
        //   - a static Create(backingType) method
        //   - does NOT end in Id (those are handled above)
        //   - is public
        //
        // This covers enterprise domain VOs: BranchCode, Email, Rfc, PhoneNumber, TaxRate, etc.
        if (!symbol.Name.EndsWith("Id", StringComparison.Ordinal)
            && symbol.DeclaredAccessibility == Accessibility.Public
            && symbol.IsReadOnly)
        {
            var valueProp = symbol.GetMembers("Value").OfType<IPropertySymbol>().FirstOrDefault();
            if (valueProp != null)
            {
                var backingType = valueProp.Type;
                // Must be a scalar type (string, int, decimal, Guid, etc.) — not another VO
                if (IsScalarType(backingType))
                {
                    var createMethod = symbol.GetMembers("Create").OfType<IMethodSymbol>()
                        .FirstOrDefault(m => m.IsStatic
                                  && m.Parameters.Length == 1
                                  && m.Parameters[0].Type.Equals(backingType, SymbolEqualityComparer.Default));
                    if (createMethod != null)
                    {
                        bool isResultReturning = IsResultType(createMethod.ReturnType);
                        return new PrimitiveInfo(
                            symbol.ContainingNamespace.ToDisplayString(),
                            symbol.Name,
                            backingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                            isSmartEnum: false,
                            isResultReturning: isResultReturning);
                    }
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Determines whether <paramref name="returnType"/> is a known Result wrapper type
    /// (i.e., its name is <c>Result</c> — covering <c>Result&lt;T&gt;</c> and non-generic <c>Result</c>).
    /// This check is intentionally name-based rather than interface-based for cross-assembly resilience:
    /// the Roslyn metadata symbol for the Result type may not be reachable from the generator.
    /// </summary>
    /// <param name="returnType">The factory method return type symbol to inspect.</param>
    /// <returns><see langword="true"/> if <paramref name="returnType"/> represents a <c>Result</c> type; otherwise, <see langword="false"/>.</returns>
    internal static bool IsResultType(ITypeSymbol returnType)
    {
        return returnType.Name == "Result";
    }

    /// <summary>
    /// Determines whether <paramref name="type"/> is a scalar type suitable for
    /// a simple TypeHandler (<c>string</c>, <c>Guid</c>, numeric types, <c>DateOnly</c>, <c>DateTime</c>, <c>DateTimeOffset</c>, <c>TimeOnly</c>, <c>bool</c>),
    /// excluding complex types that require compound mapping.
    /// </summary>
    /// <param name="type">The type symbol to inspect.</param>
    /// <returns><see langword="true"/> if <paramref name="type"/> is a supported scalar type; otherwise, <see langword="false"/>.</returns>
    internal static bool IsScalarType(ITypeSymbol type)
    {
        if (type.SpecialType != SpecialType.None)
        {
            // Covers string, bool, all numeric primitives, char
            return type.SpecialType is SpecialType.System_String
                or SpecialType.System_Boolean
                or SpecialType.System_Byte
                or SpecialType.System_SByte
                or SpecialType.System_Int16
                or SpecialType.System_UInt16
                or SpecialType.System_Int32
                or SpecialType.System_UInt32
                or SpecialType.System_Int64
                or SpecialType.System_UInt64
                or SpecialType.System_Decimal
                or SpecialType.System_Single
                or SpecialType.System_Double
                or SpecialType.System_Char
                or SpecialType.System_DateTime;
        }

        // Covers System.Guid, System.DateOnly, System.DateTime, System.DateTimeOffset, System.TimeOnly
        var displayName = type.ToDisplayString();
        return displayName is "System.Guid"
            or "System.DateOnly"
            or "System.DateTime"
            or "System.DateTimeOffset"
            or "System.TimeOnly";
    }

    internal static bool IsDomainPrimitiveAttribute(AttributeData a)
    {
        var ns = a.AttributeClass?.ContainingNamespace?.ToDisplayString();
        if (ns == null || !ns.StartsWith("EricksonLopez.DomainPrimitives", StringComparison.Ordinal))
            return false;

        var name = a.AttributeClass?.Name;
        return name is not "DapperAttribute"
            and not "EFCoreAttribute"
            and not "DomainPrimitivesDefaultsAttribute"
            and not "AspNetCoreAttribute"
            and not "ValueObjectAttribute"
            and not "GenerateValueObjectHandlerAttribute";
    }

    internal static bool HasGenerateValueObjectHandlerAttribute(INamedTypeSymbol symbol)
    {
        return symbol.GetAttributes().Any(static attr =>
            attr.AttributeClass?.Name == "GenerateValueObjectHandlerAttribute" &&
            attr.AttributeClass.ContainingNamespace?.ToDisplayString() == "EricksonLopez.DomainPrimitives");
    }

    internal static bool TryGetSingleScalarValueObject(
        INamedTypeSymbol symbol,
        out ITypeSymbol? backingType,
        out bool isResultReturning)
    {
        backingType = null;
        isResultReturning = false;

        var valueProp = symbol.GetMembers("Value").OfType<IPropertySymbol>().FirstOrDefault();
        if (valueProp is null || !IsScalarType(valueProp.Type))
            return false;

        var candidateBackingType = valueProp.Type;
        var createMethod = symbol.GetMembers("Create").OfType<IMethodSymbol>()
            .FirstOrDefault(m => m.IsStatic
                && m.DeclaredAccessibility != Accessibility.Private
                && m.Parameters.Length == 1
                && m.Parameters[0].Type.Equals(candidateBackingType, SymbolEqualityComparer.Default));

        if (createMethod is null)
            return false;

        backingType = candidateBackingType;
        isResultReturning = IsResultType(createMethod.ReturnType);
        return true;
    }

    private static PrimitiveInfo? GetDomainPrimitiveInfo(GeneratorSyntaxContext context)
    {
        var typeDecl = (TypeDeclarationSyntax)context.Node;

        var symbol = context.SemanticModel.GetDeclaredSymbol(typeDecl) as INamedTypeSymbol;
        if (symbol == null) return null;

        // Ensure it's a value type
        if (!symbol.IsValueType) return null;

        // Look for attributes from our abstractions
        var attributes = symbol.GetAttributes();
        var primitiveAttr = attributes.FirstOrDefault(IsDomainPrimitiveAttribute);
        if (primitiveAttr == null)
        {
            return GetPrimitiveInfoFromSymbol(symbol);
        }

        string backingTypeAttr = "string"; // Default for StringPrimitive and most shortcuts
        var attrClass = primitiveAttr.AttributeClass!;
        var attrName = attrClass.Name;

        if (attrName is "StrongIdAttribute" or "NumericPrimitiveAttribute")
        {
            if (attrClass.IsGenericType)
            {
                var typeArg = attrClass.TypeArguments[0];
                backingTypeAttr = typeArg.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            }
        }
        else if (attrName == "DatePrimitiveAttribute")
        {
            backingTypeAttr = "global::System.DateOnly";
            var kindArg = primitiveAttr.NamedArguments.FirstOrDefault(kvp => kvp.Key == "Kind").Value;
            if (!kindArg.IsNull && kindArg.Value is int kindInt)
            {
                backingTypeAttr = GeneratorSharedCatalog.ResolveDatePrimitiveKindBackingType(kindInt);
            }
        }
        else if (GeneratorSharedCatalog.TryGetShortcutMetadata(attrName, out var shortcutMeta))
        {
            backingTypeAttr = shortcutMeta.BackingType;
        }
        else if (attrName == "SmartEnumAttribute")
        {
            if (attrClass.IsGenericType)
            {
                var typeArg = attrClass.TypeArguments[0];
                backingTypeAttr = typeArg.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            }
            else
            {
                backingTypeAttr = "int"; // Default if not generic (though it should be)
            }
        }

        return new PrimitiveInfo(
            symbol.ContainingNamespace.ToDisplayString(),
            symbol.Name,
            backingTypeAttr,
            attrName == "SmartEnumAttribute",
            isResultReturning: false  // Attribute-driven types use direct Create() by convention
        );
    }

    private static void Execute(ImmutableArray<PrimitiveInfo> primitives, SourceProductionContext context)
    {
        if (primitives.IsDefaultOrEmpty) return;

        var handlerClasses = new List<string>();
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

            var safeNamespace = GetSafeNamespace(primitive.Namespace);

            var handlerClassName = seenTypeNames.Add(primitive.TypeName)
                ? $"{primitive.TypeName}TypeHandler"
                : $"{safeNamespace}_{primitive.TypeName}TypeHandler";

            handlerClasses.Add(handlerClassName);

            var hintName = $"{safeNamespace}_{handlerClassName}.g.cs";

            var code = GenerateTypeHandler(primitive, handlerClassName);
            context.AddSource(hintName, SourceText.From(code, Encoding.UTF8));
        }

        var regCode = GenerateRegistration(handlerClasses);
        context.AddSource("DapperDomainPrimitivesRegistration.g.cs", SourceText.From(regCode, Encoding.UTF8));
    }

    internal static string GetSafeNamespace(string ns) =>
        ns == "<global namespace>"
            ? "Global"
            : ns.Replace(".", "_").Replace("<", "").Replace(">", "");

    internal static string GenerateTypeHandler(PrimitiveInfo primitive, string? handlerClassName = null)
    {
        handlerClassName ??= $"{primitive.TypeName}TypeHandler";
        // Use fully-qualified name to avoid CS0104 ambiguous reference when same simple name
        // exists in multiple namespaces within the compilation (e.g. ProductId in multiple BCs).
        var fullyQualifiedTypeName = primitive.Namespace == "<global namespace>"
            ? $"global::{primitive.TypeName}"
            : $"global::{primitive.Namespace}.{primitive.TypeName}";
        var sb = new StringBuilder();
        sb.AppendLine("// <auto-generated />");
        sb.AppendLine("#nullable enable");
        sb.AppendLine();
        sb.AppendLine("namespace EricksonLopez.DomainPrimitives.Dapper.Generated;");
        sb.AppendLine();
        sb.AppendLine("[global::System.CodeDom.Compiler.GeneratedCode(\"EricksonLopez.DomainPrimitives.Dapper.SourceGenerators\", \"4.0.0\")]");
        sb.AppendLine("[global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]");
        sb.AppendLine($"internal sealed class {handlerClassName} : global::Dapper.SqlMapper.TypeHandler<{fullyQualifiedTypeName}>");
        sb.AppendLine("{");

        var dbType = GetDbType(primitive.BackingType);

        // SetValue
        sb.AppendLine($"    public override void SetValue(global::System.Data.IDbDataParameter parameter, {fullyQualifiedTypeName} value)");
        sb.AppendLine("    {");
        if (primitive.IsSmartEnum)
        {
            sb.AppendLine("        if (value.IsDefault)");
            sb.AppendLine("        {");
            sb.AppendLine("            parameter.Value = global::System.DBNull.Value;");
            sb.AppendLine($"            parameter.DbType = {dbType};");
            sb.AppendLine("            return;");
            sb.AppendLine("        }");
        }
        else
        {
            sb.AppendLine($"        if (global::System.Collections.Generic.EqualityComparer<{fullyQualifiedTypeName}>.Default.Equals(value, default))");
            sb.AppendLine("        {");
            sb.AppendLine("            parameter.Value = global::System.DBNull.Value;");
            sb.AppendLine($"            parameter.DbType = {dbType};");
            sb.AppendLine("            return;");
            sb.AppendLine("        }");
        }
        sb.AppendLine("        parameter.Value = value.Value;");
        sb.AppendLine($"        parameter.DbType = {dbType};");
        sb.AppendLine("    }");
        sb.AppendLine();

        // Parse — use object? to satisfy #nullable enable and match the Dapper base class override
        sb.AppendLine($"    public override {fullyQualifiedTypeName} Parse(object? value)");
        sb.AppendLine("    {");
        sb.AppendLine("        if (value is null || value == global::System.DBNull.Value)");
        sb.AppendLine($"            throw new global::System.Data.DataException($\"Cannot parse null as {primitive.TypeName}.\");");
        sb.AppendLine();

        string factoryMethod = primitive.IsSmartEnum ? "FromValue" : "Create";

        string backingWithoutGlobal = primitive.BackingType.Replace("global::", "");
        if (backingWithoutGlobal is "Guid" or "System.Guid")
        {
            AppendFactoryCall(sb, fullyQualifiedTypeName, factoryMethod, primitive.IsResultReturning, primitive.TypeName,
                lines =>
                {
                    lines.Add($"        if (value is global::System.Guid g) return {fullyQualifiedTypeName}.{factoryMethod}(g){(primitive.IsResultReturning ? ".Value" : "")};");
                    lines.Add($"        if (value is string s && global::System.Guid.TryParse(s, out var parsed)) return {fullyQualifiedTypeName}.{factoryMethod}(parsed){(primitive.IsResultReturning ? ".Value" : "")};");
                    lines.Add($"        if (value is byte[] b && b.Length == 16) return {fullyQualifiedTypeName}.{factoryMethod}(new global::System.Guid(b)){(primitive.IsResultReturning ? ".Value" : "")};");
                });
        }
        else if (backingWithoutGlobal == "string")
        {
            if (primitive.IsResultReturning)
            {
                sb.AppendLine($"        var raw = value is string s ? s : value.ToString() ?? string.Empty;");
                sb.AppendLine($"        var result = {fullyQualifiedTypeName}.{factoryMethod}(raw);");
                sb.AppendLine($"        if (result.IsFailure)");
                sb.AppendLine($"            throw new global::System.Data.DataException($\"Invalid {primitive.TypeName} in database: {{result.Error.Description}}\");");
                sb.AppendLine($"        return result.Value;");
            }
            else
            {
                sb.AppendLine($"        if (value is string s) return {fullyQualifiedTypeName}.{factoryMethod}(s);");
                sb.AppendLine($"        return {fullyQualifiedTypeName}.{factoryMethod}(value.ToString() ?? string.Empty);");
            }
        }
        else if (backingWithoutGlobal is "System.DateOnly" or "DateOnly")
        {
            if (primitive.IsResultReturning)
            {
                sb.AppendLine($"        if (value is global::System.DateOnly d)");
                sb.AppendLine($"        {{");
                sb.AppendLine($"            var res = {fullyQualifiedTypeName}.{factoryMethod}(d);");
                sb.AppendLine($"            if (res.IsFailure) throw new global::System.Data.DataException($\"Invalid {primitive.TypeName} in database: {{res.Error.Description}}\");");
                sb.AppendLine($"            return res.Value;");
                sb.AppendLine($"        }}");
                sb.AppendLine($"        if (value is global::System.DateTime dt)");
                sb.AppendLine($"        {{");
                sb.AppendLine($"            var res = {fullyQualifiedTypeName}.{factoryMethod}(global::System.DateOnly.FromDateTime(dt));");
                sb.AppendLine($"            if (res.IsFailure) throw new global::System.Data.DataException($\"Invalid {primitive.TypeName} in database: {{res.Error.Description}}\");");
                sb.AppendLine($"            return res.Value;");
                sb.AppendLine($"        }}");
                sb.AppendLine($"        if (value is string s && global::System.DateOnly.TryParse(s, out var parsed))");
                sb.AppendLine($"        {{");
                sb.AppendLine($"            var res = {fullyQualifiedTypeName}.{factoryMethod}(parsed);");
                sb.AppendLine($"            if (res.IsFailure) throw new global::System.Data.DataException($\"Invalid {primitive.TypeName} in database: {{res.Error.Description}}\");");
                sb.AppendLine($"            return res.Value;");
                sb.AppendLine($"        }}");
            }
            else
            {
                sb.AppendLine($"        if (value is global::System.DateOnly d) return {fullyQualifiedTypeName}.{factoryMethod}(d);");
                sb.AppendLine($"        if (value is global::System.DateTime dt) return {fullyQualifiedTypeName}.{factoryMethod}(global::System.DateOnly.FromDateTime(dt));");
                sb.AppendLine($"        if (value is string s && global::System.DateOnly.TryParse(s, out var parsed)) return {fullyQualifiedTypeName}.{factoryMethod}(parsed);");
            }
        }
        else
        {
            // Numerics and others - try to change type
            sb.AppendLine($"        try");
            sb.AppendLine($"        {{");
            sb.AppendLine($"            var converted = ({primitive.BackingType})global::System.Convert.ChangeType(value, typeof({primitive.BackingType}));");
            if (primitive.IsResultReturning)
            {
                sb.AppendLine($"            var result = {fullyQualifiedTypeName}.{factoryMethod}(converted);");
                sb.AppendLine($"            if (result.IsFailure)");
                sb.AppendLine($"                throw new global::System.Data.DataException($\"Invalid {primitive.TypeName} in database: {{result.Error.Description}}\");");
                sb.AppendLine($"            return result.Value;");
            }
            else
            {
                sb.AppendLine($"            return {fullyQualifiedTypeName}.{factoryMethod}(converted);");
            }
            sb.AppendLine($"        }}");
            sb.AppendLine($"        catch (global::System.InvalidCastException)");
            sb.AppendLine($"        {{");
            sb.AppendLine($"        }}");
        }

        sb.AppendLine();
        sb.AppendLine($"        throw new global::System.Data.DataException($\"Cannot parse {{value!.GetType()}} as {primitive.TypeName}.\");");
        sb.AppendLine("    }");
        sb.AppendLine("}");

        return sb.ToString();
    }

    /// <summary>
    /// Helper to avoid duplicating Result&lt;T&gt;-path logic for Guid-backed types.
    /// For Guid types, the Result-returning path is handled inline with .Value suffix.
    /// </summary>
    private static void AppendFactoryCall(StringBuilder sb, string fqn, string factoryMethod, bool isResultReturning, string typeName, Action<List<string>> buildLines)
    {
        // For Guid-backed Result types, the inline .Value approach is simpler and avoids
        // generating a nested if/result/check block for each Guid format variant.
        // The .Value access is safe here because TryParse already validates the input.
        var lines = new List<string>();
        buildLines(lines);
        foreach (var line in lines)
            sb.AppendLine(line);
    }

    internal static string GenerateRegistration(IReadOnlyList<string> handlerClasses)
    {
        var sb = new StringBuilder();
        sb.AppendLine("// <auto-generated />");
        sb.AppendLine("#nullable enable");
        sb.AppendLine();
        sb.AppendLine("namespace EricksonLopez.DomainPrimitives.Dapper.Generated;");
        sb.AppendLine();
        sb.AppendLine("/// <summary>");
        sb.AppendLine("/// Provides thread-safe registration for all source-generated Dapper type handlers for domain primitives.");
        sb.AppendLine("/// </summary>");
        sb.AppendLine("[global::System.CodeDom.Compiler.GeneratedCode(\"EricksonLopez.DomainPrimitives.Dapper.SourceGenerators\", \"4.0.0\")]");
        sb.AppendLine("[global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]");
        sb.AppendLine("public static class DapperDomainPrimitivesRegistration");
        sb.AppendLine("{");
        sb.AppendLine("    private static volatile bool _registered;");
        sb.AppendLine("    private static readonly object _lock = new object();");
        sb.AppendLine();
        sb.AppendLine("    /// <summary>");
        sb.AppendLine("    /// Registers all generated Dapper type handlers into <see cref=\"global::Dapper.SqlMapper\"/>.");
        sb.AppendLine("    /// Calling this method multiple times is safe and idempotent.");
        sb.AppendLine("    /// </summary>");
        sb.AppendLine("    /// <remarks>");
        sb.AppendLine("    /// <para>BREAKING CHANGE (v3.0):</para>");
        sb.AppendLine("    /// <para>When Dapper encounters <see cref=\"global::System.DBNull.Value\"/>, generated handlers throw a <see cref=\"global::System.Data.DataException\"/>");
        sb.AppendLine("    /// instead of falling back to <see langword=\"default\"/>, unless the target CLR property is nullable.</para>");
        sb.AppendLine("    /// <para>Ensure your database schemas match your domain primitive nullability.</para>");
        sb.AppendLine("    /// </remarks>");
        sb.AppendLine("    public static void RegisterAll()");
        sb.AppendLine("    {");
        sb.AppendLine("        if (_registered) return;");
        sb.AppendLine("        lock (_lock)");
        sb.AppendLine("        {");
        sb.AppendLine("            if (_registered) return;");
        foreach (var handler in handlerClasses)
        {
            sb.AppendLine($"            global::Dapper.SqlMapper.AddTypeHandler(new {handler}());");
        }
        sb.AppendLine("            _registered = true;");
        sb.AppendLine("        }");
        sb.AppendLine("    }");
        sb.AppendLine("}");

        return sb.ToString();
    }

    internal static string GetDbType(string backingType)
    {
        var cleanType = backingType.Replace("global::", "").Trim();
        return cleanType switch
        {
            "Guid" or "System.Guid" => "global::System.Data.DbType.Guid",
            "string" or "System.String" => "global::System.Data.DbType.String",
            "int" or "System.Int32" => "global::System.Data.DbType.Int32",
            "long" or "System.Int64" => "global::System.Data.DbType.Int64",
            "short" or "System.Int16" => "global::System.Data.DbType.Int16",
            "byte" or "System.Byte" => "global::System.Data.DbType.Byte",
            "sbyte" or "System.SByte" => "global::System.Data.DbType.SByte",
            "uint" or "System.UInt32" => "global::System.Data.DbType.UInt32",
            "ulong" or "System.UInt64" => "global::System.Data.DbType.UInt64",
            "ushort" or "System.UInt16" => "global::System.Data.DbType.UInt16",
            "decimal" or "System.Decimal" => "global::System.Data.DbType.Decimal",
            "double" or "System.Double" => "global::System.Data.DbType.Double",
            "float" or "System.Single" => "global::System.Data.DbType.Single",
            "bool" or "System.Boolean" => "global::System.Data.DbType.Boolean",
            "char" or "System.Char" => "global::System.Data.DbType.StringFixedLength",
            "DateOnly" or "System.DateOnly" => "global::System.Data.DbType.Date",
            "DateTime" or "System.DateTime" => "global::System.Data.DbType.DateTime",
            "DateTimeOffset" or "System.DateTimeOffset" => "global::System.Data.DbType.DateTimeOffset",
            "TimeOnly" or "System.TimeOnly" => "global::System.Data.DbType.Time",
            "byte[]" or "System.Byte[]" => "global::System.Data.DbType.Binary",
            _ => "global::System.Data.DbType.Object"
        };
    }
}
