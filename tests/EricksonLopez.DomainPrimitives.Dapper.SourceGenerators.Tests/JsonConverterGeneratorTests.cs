// Copyright © Erickson Lopez. MIT License.
using System;
using System.Linq;
using AwesomeAssertions;
using EricksonLopez.DomainPrimitives.Dapper.SourceGenerators;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace EricksonLopez.DomainPrimitives.Dapper.SourceGenerators.Tests;

/// <summary>
/// Unit tests for <see cref="JsonConverterGenerator"/>.
/// Verifies that the generator emits the correct JsonConverter and registration code
/// for each supported backing type and discovery mechanism.
/// </summary>
public sealed class JsonConverterGeneratorTests
{
    private static Compilation CreateCompilation(string source)
    {
        const string dummyInfrastructure = @"
namespace EricksonLopez.DomainPrimitives
{
    public interface IEntityId
    {
        System.Guid Value { get; }
    }
    public interface IEntityId<TSelf> where TSelf : IEntityId<TSelf>
    {
        System.Guid Value { get; }
        static abstract TSelf Create(System.Guid value);
    }
    public interface IStrongId<TSelf, TValue>
    {
        TValue Value { get; }
        static abstract TSelf Create(TValue value);
    }
    public class StrongIdAttribute<T> : System.Attribute { }
    public class DomainPrimitivesDefaultsAttribute : System.Attribute { }
}";

        var syntaxTrees = new[]
        {
            CSharpSyntaxTree.ParseText(source),
            CSharpSyntaxTree.ParseText(dummyInfrastructure),
        };

        var references = AppDomain.CurrentDomain.GetAssemblies()
            .Append(typeof(System.Text.Json.Serialization.JsonConverter).Assembly)
            .Distinct()
            .Where(a => !a.IsDynamic && !string.IsNullOrWhiteSpace(a.Location))
            .Select(a => MetadataReference.CreateFromFile(a.Location))
            .Cast<MetadataReference>()
            .ToArray();

        return CSharpCompilation.Create(
            "compilation",
            syntaxTrees,
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
    }

    private static string RunGenerator(string source)
    {
        var compilation = CreateCompilation(source);
        var generator = new JsonConverterGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);
        return string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));
    }

    [Fact]
    public void Generator_WithGuidBackedIEntityId_ShouldGenerateJsonConverter()
    {
        const string source = @"
namespace TestNamespace;
public readonly record struct OrderId(System.Guid Value)
    : EricksonLopez.DomainPrimitives.IEntityId<OrderId>
{
    public static OrderId Create(System.Guid value) => new(value);
    public bool IsEmpty => Value == System.Guid.Empty;
}";

        var generatedSource = RunGenerator(source);

        generatedSource.Should().Contain("OrderIdJsonConverter");
        generatedSource.Should().Contain("JsonConverter<global::TestNamespace.OrderId>");
        generatedSource.Should().Contain("reader.GetGuid()");
        generatedSource.Should().Contain("writer.WriteStringValue(value.Value)");
        generatedSource.Should().Contain("global::TestNamespace.OrderId.Create(");
    }

    [Fact]
    public void Generator_WithConventionBasedGuidId_ShouldGenerateJsonConverter()
    {
        const string source = @"
namespace TestNamespace;
public readonly record struct CustomerId(System.Guid Value)
{
    public static CustomerId Create(System.Guid value) => new(value);
}";

        var generatedSource = RunGenerator(source);

        generatedSource.Should().Contain("CustomerIdJsonConverter");
        generatedSource.Should().Contain("reader.GetGuid()");
    }

    [Fact]
    public void Generator_WithStringBackedId_ShouldEmitGetStringRead()
    {
        // Convention-based: must end in 'Id', have a Value property, and static Create(string)
        const string source = @"
namespace TestNamespace;
public readonly record struct CountryCodeId(string Value)
{
    public static CountryCodeId Create(string value) => new(value);
}";

        var generatedSource = RunGenerator(source);

        generatedSource.Should().Contain("CountryCodeIdJsonConverter");
        generatedSource.Should().Contain("reader.GetString()");
        generatedSource.Should().Contain("writer.WriteStringValue(value.Value)");
    }

    [Fact]
    public void Generator_WithIntBackedId_ShouldEmitGetInt32Read()
    {
        const string source = @"
namespace TestNamespace;
public readonly record struct SequenceId(int Value)
{
    public static SequenceId Create(int value) => new(value);
}";

        var generatedSource = RunGenerator(source);

        generatedSource.Should().Contain("SequenceIdJsonConverter");
        generatedSource.Should().Contain("reader.GetInt32()");
        generatedSource.Should().Contain("writer.WriteNumberValue(value.Value)");
    }

    [Fact]
    public void Generator_WithLongBackedId_ShouldEmitGetInt64Read()
    {
        const string source = @"
namespace TestNamespace;
public readonly record struct TraceId(long Value)
{
    public static TraceId Create(long value) => new(value);
}";

        var generatedSource = RunGenerator(source);

        generatedSource.Should().Contain("TraceIdJsonConverter");
        generatedSource.Should().Contain("reader.GetInt64()");
        generatedSource.Should().Contain("writer.WriteNumberValue(value.Value)");
    }

    [Fact]
    public void Generator_WithDecimalBackedId_ShouldEmitGetDecimalRead()
    {
        const string source = @"
namespace TestNamespace;
public readonly record struct AmountId(decimal Value)
{
    public static AmountId Create(decimal value) => new(value);
}";

        var generatedSource = RunGenerator(source);

        generatedSource.Should().Contain("AmountIdJsonConverter");
        generatedSource.Should().Contain("reader.GetDecimal()");
        generatedSource.Should().Contain("writer.WriteNumberValue(value.Value)");
    }

    [Fact]
    public void Generator_WithMultipleIds_ShouldEmitRegistrationClass()
    {
        const string source = @"
namespace TestNamespace;
public readonly record struct SaleId(System.Guid Value)
{
    public static SaleId Create(System.Guid value) => new(value);
}
public readonly record struct InvoiceId(System.Guid Value)
{
    public static InvoiceId Create(System.Guid value) => new(value);
}";

        var generatedSource = RunGenerator(source);

        generatedSource.Should().Contain("DomainPrimitivesJsonRegistration");
        generatedSource.Should().Contain("RegisterAll");
        generatedSource.Should().Contain("new SaleIdJsonConverter()");
        generatedSource.Should().Contain("new InvoiceIdJsonConverter()");
    }

    [Fact]
    public void Generator_GeneratedConverter_ShouldNotContainReflectionCalls()
    {
        const string source = @"
namespace TestNamespace;
public readonly record struct ProductId(System.Guid Value)
{
    public static ProductId Create(System.Guid value) => new(value);
}";

        var generatedSource = RunGenerator(source);

        generatedSource.Should().NotContain("GetType()");
        generatedSource.Should().NotContain("Activator.CreateInstance");
        generatedSource.Should().NotContain("BindingFlags");
    }

    [Fact]
    public void Generator_WithGuidBackedId_ShouldEmitNullCheck()
    {
        const string source = @"
namespace TestNamespace;
public readonly record struct TenantId(System.Guid Value)
{
    public static TenantId Create(System.Guid value) => new(value);
}";

        var generatedSource = RunGenerator(source);

        generatedSource.Should().Contain("JsonTokenType.Null");
        generatedSource.Should().Contain("throw new global::System.Text.Json.JsonException");
    }

    [Fact]
    public void Generator_WithNonIdConventionType_ShouldNotGenerate()
    {
        const string source = @"
namespace TestNamespace;
public readonly record struct Money(decimal Amount)
{
    public static Money Create(decimal value) => new(value);
}";

        var generatedSource = RunGenerator(source);

        generatedSource.Should().NotContain("MoneyJsonConverter");
    }

    [Fact]
    public void Generator_GeneratedClasses_ShouldBeDecoratedWithExcludeFromCodeCoverage()
    {
        const string source = @"
namespace TestNamespace;
public readonly record struct CompanyId(System.Guid Value)
{
    public static CompanyId Create(System.Guid value) => new(value);
}";

        var generatedSource = RunGenerator(source);

        generatedSource.Should().Contain("ExcludeFromCodeCoverage");
    }

    [Fact]
    public void Generator_RegistrationClass_ShouldUseLockForThreadSafety()
    {
        const string source = @"
namespace TestNamespace;
public readonly record struct UserId(System.Guid Value)
{
    public static UserId Create(System.Guid value) => new(value);
}";

        var generatedSource = RunGenerator(source);

        generatedSource.Should().Contain("_lock");
        generatedSource.Should().Contain("lock (");
        generatedSource.Should().Contain("global::System.Runtime.CompilerServices.ConditionalWeakTable<global::System.Text.Json.JsonSerializerOptions, object>");
        generatedSource.Should().Contain("_registeredOptions");
    }

    [Fact]
    public void Generator_GeneratedCode_ShouldBeInCorrectNamespace()
    {
        const string source = @"
namespace TestNamespace;
public readonly record struct ItemId(System.Guid Value)
{
    public static ItemId Create(System.Guid value) => new(value);
}";

        var generatedSource = RunGenerator(source);

        generatedSource.Should().Contain("namespace EricksonLopez.DomainPrimitives.Dapper.Generated");
    }

    [Fact]
    public void Generator_GeneratedCode_ShouldHaveAutoGeneratedHeader()
    {
        const string source = @"
namespace TestNamespace;
public readonly record struct CatalogId(System.Guid Value)
{
    public static CatalogId Create(System.Guid value) => new(value);
}";

        var generatedSource = RunGenerator(source);

        generatedSource.Should().Contain("// <auto-generated />");
    }

    [Fact]
    public void Generator_WithNoEligibleTypes_ShouldNotEmitAnyOutput()
    {
        const string source = @"
namespace TestNamespace;
public class MyService { }";

        var compilation = CreateCompilation(source);
        var generator = new JsonConverterGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        outputCompilation.SyntaxTrees.Count().Should().Be(2);
    }

    [Fact]
    public void Generator_WithNamespaceCollision_EmitsSafeNamespacePrefixedConverter()
    {
        const string source = @"
namespace NS1
{
    public readonly record struct ProductId(System.Guid Value)
    {
        public static ProductId Create(System.Guid value) => new(value);
    }
}
namespace NS2
{
    public readonly record struct ProductId(System.Guid Value)
    {
        public static ProductId Create(System.Guid value) => new(value);
    }
}";
        var generatedSource = RunGenerator(source);

        generatedSource.Should().Contain("class ProductIdJsonConverter");
        generatedSource.Should().Contain("class NS2_ProductIdJsonConverter");
    }

    [Fact]
    public void Generator_WithStrongIdInterface_EmitsCorrectConverter()
    {
        const string source = @"
namespace TestNamespace;
public readonly record struct LongId(long Value) : EricksonLopez.DomainPrimitives.IStrongId<LongId, long>
{
    public static LongId Create(long value) => new(value);
}";
        var generatedSource = RunGenerator(source);

        generatedSource.Should().Contain("LongIdJsonConverter");
        generatedSource.Should().Contain("reader.GetInt64()");
    }

    [Fact]
    public void Generator_WithNonGenericIEntityId_ShouldGenerateJsonConverter()
    {
        const string source = @"
namespace TestNamespace;
public readonly record struct LegacyId(System.Guid Value) : EricksonLopez.DomainPrimitives.IEntityId
{
    public static LegacyId Create(System.Guid value) => new(value);
}";
        var generatedSource = RunGenerator(source);

        generatedSource.Should().Contain("LegacyIdJsonConverter");
        generatedSource.Should().Contain("reader.GetGuid()");
    }

    [Fact]
    public void Generator_WithGlobalNamespacePrimitive_EmitsGlobalPrefix()
    {
        const string source = @"
[EricksonLopez.DomainPrimitives.StrongIdAttribute<System.Guid>]
public readonly record struct RootGlobalId(System.Guid Value)
{
    public static RootGlobalId Create(System.Guid value) => new(value);
}";
        var compilation = CreateCompilation(source);
        var generator = new JsonConverterGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedTrees = outputCompilation.SyntaxTrees.Skip(2).ToList();
        var generatedSource = string.Join(Environment.NewLine, generatedTrees.Select(t => t.ToString()));
        generatedSource.Should().NotContain("using <global namespace>;");
        generatedSource.Should().Contain("internal sealed class RootGlobalIdJsonConverter : global::System.Text.Json.Serialization.JsonConverter<global::RootGlobalId>");
    }

    [Fact]
    public void Generator_WithDuplicateSymbolAcrossPartialDeclarations_HandlesDeduplication()
    {
        const string source = @"
namespace ModuleA
{
    public readonly partial record struct OrderId(System.Guid Value)
    {
        public static OrderId Create(System.Guid value) => new(value);
    }

    public readonly partial record struct OrderId
    {
    }
}";
        var compilation = CreateCompilation(source);
        var generator = new JsonConverterGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedTrees = outputCompilation.SyntaxTrees.Skip(2).ToList();
        generatedTrees.Count(t => t.ToString().Contains("class OrderIdJsonConverter", StringComparison.Ordinal)).Should().Be(1);
    }

    [Fact]
    public void Generator_WithClassInsteadOfStruct_IsIgnored()
    {
        const string source = @"
namespace TestNamespace;
public class ClassId : EricksonLopez.DomainPrimitives.IStrongId<ClassId, long>
{
    public long Value { get; set; }
    public static ClassId Create(long value) => new();
}";
        var generatedTrees = RunGenerator(source);
        generatedTrees.Should().NotContain("ClassIdJsonConverter");
    }

    [Fact]
    public void Generator_WithNonMatchingInterface_IsIgnored()
    {
        const string source = @"
namespace TestNamespace
{
    public interface IOtherInterface<T1, T2> { }
    public readonly record struct NonIdStruct(long Value) : IOtherInterface<NonIdStruct, long>
    {
    }
}";
        var generatedTrees = RunGenerator(source);
        generatedTrees.Should().NotContain("NonIdStructJsonConverter");
    }

    [Fact]
    public void Generator_WithIdEndingWithoutCreate_IsIgnored()
    {
        const string source = @"
namespace TestNamespace;
public readonly record struct NoCreateId(long Value);
";
        var generatedTrees = RunGenerator(source);
        generatedTrees.Should().NotContain("NoCreateIdJsonConverter");
    }

    [Fact]
    public void Execute_WhenJsonConverterTypeIsMissing_DoesNotEmitJsonSources()
    {
        const string source = @"
namespace TestNamespace;
public readonly record struct OrderId(System.Guid Value)
{
    public static OrderId Create(System.Guid value) => new(value);
}";
        var referencesWithoutJson = Basic.Reference.Assemblies.Net80.References.All
            .Where(r => r.Display is null || !r.Display.Contains("System.Text.Json", StringComparison.OrdinalIgnoreCase))
            .ToArray();

        var compilation = CSharpCompilation.Create(
            "NoJsonAssembly",
            new[] { CSharpSyntaxTree.ParseText(source) },
            referencesWithoutJson,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var generator = new JsonConverterGenerator();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);
        driver = driver.RunGenerators(compilation);

        driver.GetRunResult().GeneratedTrees.Should().BeEmpty();
    }

    [Fact]
    public void Execute_PresentationWithoutDapper_EmitsCompilableJsonConvertersAndRegistersMultipleOptionsInstances()
    {
        const string domainSource = @"
namespace Domain.Common
{
    public readonly struct Error
    {
        public string Description { get; }
        public Error(string description) => Description = description;
    }

    public readonly struct Result<T>
    {
        public bool IsFailure { get; }
        public T Value { get; }
        public Error Error { get; }
        private Result(bool isFailure, T value, Error error)
        {
            IsFailure = isFailure;
            Value = value;
            Error = error;
        }
        public static Result<T> Success(T value) => new(false, value, default);
        public static Result<T> Failure(string description) => new(true, default!, new Error(description));
    }

    public interface IEntityId<TSelf>
    {
        System.Guid Value { get; }
    }
}

namespace Domain.Sales
{
    using Domain.Common;
    using System;

    public readonly record struct SaleId(Guid Value) : IEntityId<SaleId>
    {
        public static Result<SaleId> Create(Guid value) =>
            value == Guid.Empty ? Result<SaleId>.Failure(""SaleId cannot be empty."") : Result<SaleId>.Success(new SaleId(value));
    }

    internal readonly record struct InternalDraftId(Guid Value) : IEntityId<InternalDraftId>
    {
        public static InternalDraftId Create(Guid value) => new(value);
    }
}
";
        const string multiTenancySource = @"
namespace EricksonLopez.MultiTenancy
{
    public readonly record struct TenantId(System.Guid Value)
    {
        public static TenantId Create(System.Guid value) => new(value);
    }
}
";
        var netReferences = AppDomain.CurrentDomain.GetAssemblies()
            .Append(typeof(System.Text.Json.JsonSerializerOptions).Assembly)
            .Distinct()
            .Where(a => !a.IsDynamic && !string.IsNullOrWhiteSpace(a.Location) && !a.GetName().Name!.StartsWith("Dapper", StringComparison.Ordinal))
            .Select(a => MetadataReference.CreateFromFile(a.Location))
            .Cast<MetadataReference>()
            .ToArray();

        var domainComp = CSharpCompilation.Create(
            "Domain",
            new[] { CSharpSyntaxTree.ParseText(domainSource) },
            netReferences,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using var domainStream = new System.IO.MemoryStream();
        domainComp.Emit(domainStream).Success.Should().BeTrue();
        var domainBytes = domainStream.ToArray();

        var mtComp = CSharpCompilation.Create(
            "EricksonLopez.MultiTenancy",
            new[] { CSharpSyntaxTree.ParseText(multiTenancySource) },
            netReferences,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using var mtStream = new System.IO.MemoryStream();
        mtComp.Emit(mtStream).Success.Should().BeTrue();
        var mtBytes = mtStream.ToArray();

        var presentationComp = CSharpCompilation.Create(
            "Presentation",
            new[] { CSharpSyntaxTree.ParseText("namespace Presentation; public sealed class Marker {}") },
            netReferences.Concat(new[]
            {
                MetadataReference.CreateFromImage(domainBytes),
                MetadataReference.CreateFromImage(mtBytes)
            }),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        GeneratorDriver driver = CSharpGeneratorDriver.Create(new DapperTypeHandlerGenerator(), new JsonConverterGenerator());
        driver = driver.RunGeneratorsAndUpdateCompilation(presentationComp, out var updatedPresentationComp, out var genDiagnostics);
        genDiagnostics.Should().BeEmpty();

        var emitDiagnostics = updatedPresentationComp.GetDiagnostics()
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .ToList();
        emitDiagnostics.Should().BeEmpty("Presentation does not reference Dapper and must compile cleanly");

        var generatedCode = string.Join("\n", driver.GetRunResult().GeneratedTrees.Select(t => t.ToString()));
        generatedCode.Should().Contain("SaleIdJsonConverter");
        generatedCode.Should().Contain("result.IsFailure ? throw new global::System.Text.Json.JsonException");
        generatedCode.Should().NotContain("InternalDraftIdJsonConverter");
        generatedCode.Should().NotContain("TenantIdJsonConverter");
        generatedCode.Should().NotContain("SaleIdTypeHandler");

        using var presentationStream = new System.IO.MemoryStream();
        updatedPresentationComp.Emit(presentationStream).Success.Should().BeTrue();

        var alc = new System.Runtime.Loader.AssemblyLoadContext("PresentationTestAlc", isCollectible: true);
        try
        {
            using var domainAlcStream = new System.IO.MemoryStream(domainBytes);
            var loadedDomainAssembly = alc.LoadFromStream(domainAlcStream);

            presentationStream.Seek(0, System.IO.SeekOrigin.Begin);
            var loadedAssembly = alc.LoadFromStream(presentationStream);
            var regType = loadedAssembly.GetType("EricksonLopez.DomainPrimitives.Dapper.Generated.DomainPrimitivesJsonRegistration")!;
            var registerMethod = regType.GetMethod("RegisterAll")!;

#pragma warning disable CA1869
            var mvcOptions = new System.Text.Json.JsonSerializerOptions();
            var signalrOptions = new System.Text.Json.JsonSerializerOptions();
#pragma warning restore CA1869

            registerMethod.Invoke(null, new object[] { mvcOptions });
            var countAfterFirst = mvcOptions.Converters.Count;
            countAfterFirst.Should().Be(1);

            // Idempotent on same instance
            registerMethod.Invoke(null, new object[] { mvcOptions });
            mvcOptions.Converters.Count.Should().Be(countAfterFirst);

            // Independent 2nd instance MUST also receive converters!
            registerMethod.Invoke(null, new object[] { signalrOptions });
            signalrOptions.Converters.Count.Should().Be(countAfterFirst);

            // Verify end-to-end deserialization including Result<SaleId>.IsFailure -> JsonException
            var saleIdType = loadedDomainAssembly.GetType("Domain.Sales.SaleId")!;
            var validGuid = Guid.NewGuid();
            var deserialized1 = System.Text.Json.JsonSerializer.Deserialize($"\"{validGuid}\"", saleIdType, mvcOptions);
            var deserialized2 = System.Text.Json.JsonSerializer.Deserialize($"\"{validGuid}\"", saleIdType, signalrOptions);
            deserialized1.Should().NotBeNull();
            deserialized2.Should().Be(deserialized1);

            Action deserializeEmpty = () => System.Text.Json.JsonSerializer.Deserialize($"\"{Guid.Empty}\"", saleIdType, signalrOptions);
            deserializeEmpty.Should().Throw<System.Text.Json.JsonException>()
                .WithMessage("*SaleId cannot be empty.*");
        }
        finally
        {
            alc.Unload();
        }
    }
}
