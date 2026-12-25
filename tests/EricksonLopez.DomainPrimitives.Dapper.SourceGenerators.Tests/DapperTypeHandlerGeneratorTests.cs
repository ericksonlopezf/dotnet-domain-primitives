// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using EricksonLopez.DomainPrimitives.Dapper.SourceGenerators;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace EricksonLopez.DomainPrimitives.Dapper.SourceGenerators.Tests;

public class DapperTypeHandlerGeneratorTests
{
    private static Compilation CreateCompilation(string source)
    {
        string dummyAttributes = @"
namespace EricksonLopez.DomainPrimitives
{
    public class DapperAttribute : System.Attribute { }
    public class DomainPrimitivesDefaultsAttribute : System.Attribute { }
    public class ValueObjectAttribute : System.Attribute { }
    public class StringPrimitiveAttribute : System.Attribute { }
    public class StrongIdAttribute<T> : System.Attribute { }
    public class DatePrimitiveAttribute : System.Attribute { public int Kind { get; set; } }
    public class NumericPrimitiveAttribute<T> : System.Attribute { }
    public class PercentageAttribute : System.Attribute { }
    public class SmartEnumAttribute : System.Attribute { }
    public class SmartEnumAttribute<T> : System.Attribute { }
}
namespace System
{
    public struct Guid {}
    public struct DateOnly { public static DateOnly FromDateTime(DateTime dt) => default; }
    public struct DateTime {}
    public struct TimeOnly {}
    public struct DateTimeOffset {}
}
namespace Dapper
{
    public static class SqlMapper {}
}
";
        var syntaxTrees = new[] {
            CSharpSyntaxTree.ParseText(source),
            CSharpSyntaxTree.ParseText(dummyAttributes)
        };
        var references = AppDomain.CurrentDomain.GetAssemblies()
            .Where(a => !a.IsDynamic && !string.IsNullOrWhiteSpace(a.Location))
            .Select(a => MetadataReference.CreateFromFile(a.Location))
            .Cast<MetadataReference>()
            .ToArray();

        return CSharpCompilation.Create("compilation",
            syntaxTrees,
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
    }

    [Fact]
    public void Generator_WithValidPrimitive_ShouldGenerateCode()
    {
        string source = @"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.DapperAttribute]
[EricksonLopez.DomainPrimitives.StringPrimitiveAttribute]
public readonly partial struct NameId { }
";
        var compilation = CreateCompilation(source);
        var generator = new DapperTypeHandlerGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));
        generatedSource.Should().Contain("class NameIdTypeHandler");
        generatedSource.Should().Contain("NameId.Create(s)");
    }

    [Fact]
    public void Generator_WithGuidBackedPrimitive_ShouldGenerateCode()
    {
        string source = @"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.DapperAttribute]
[EricksonLopez.DomainPrimitives.StrongIdAttribute<Guid>]
public readonly partial struct UserGuid { }
";
        var compilation = CreateCompilation(source);
        var generator = new DapperTypeHandlerGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));
        generatedSource.Should().Contain("if (value is global::System.Guid g)");
    }

    [Fact]
    public void Generator_WithDateOnlyBackedPrimitive_ShouldGenerateCode()
    {
        string source = @"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.DapperAttribute]
[EricksonLopez.DomainPrimitives.DatePrimitiveAttribute]
public readonly partial struct BirthDate { }
";
        var compilation = CreateCompilation(source);
        var generator = new DapperTypeHandlerGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));
        generatedSource.Should().Contain("DateOnly.FromDateTime");
    }

    [Fact]
    public void Generator_WithNumericBackedPrimitive_ShouldGenerateCode()
    {
        string source = @"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.DapperAttribute]
[EricksonLopez.DomainPrimitives.NumericPrimitiveAttribute<int>]
public readonly partial struct Age { }
";
        var compilation = CreateCompilation(source);
        var generator = new DapperTypeHandlerGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));
        generatedSource.Should().Contain("Convert.ChangeType");
    }

    [Fact]
    public void Generator_WithPercentageAttribute_ShouldGenerateDecimal()
    {
        string source = @"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.DapperAttribute]
[EricksonLopez.DomainPrimitives.PercentageAttribute]
public readonly partial struct Discount { }
";
        var compilation = CreateCompilation(source);
        var generator = new DapperTypeHandlerGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));
        generatedSource.Should().Contain("(decimal)global::System.Convert.ChangeType");
    }

    [Fact]
    public void Generator_WithSmartEnumAttribute_ShouldGenerateCode()
    {
        string source = @"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.DapperAttribute]
[EricksonLopez.DomainPrimitives.SmartEnumAttribute<string>]
public readonly partial struct Status { }
";
        var compilation = CreateCompilation(source);
        var generator = new DapperTypeHandlerGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));
        generatedSource.Should().Contain("Status.FromValue");
    }

    [Fact]
    public void Generator_WithNonGenericSmartEnumAttribute_ShouldGenerateInt()
    {
        string source = @"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.DapperAttribute]
[EricksonLopez.DomainPrimitives.SmartEnumAttribute]
public readonly partial struct TypeCode { }
";
        var compilation = CreateCompilation(source);
        var generator = new DapperTypeHandlerGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));
        generatedSource.Should().Contain("(int)global::System.Convert.ChangeType");
    }

    [Fact]
    public void Generator_WithDatePrimitiveKind_ShouldGenerateCorrectBackingType()
    {
        string source = @"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.DapperAttribute]
[EricksonLopez.DomainPrimitives.DatePrimitiveAttribute(Kind = 1)]
public readonly partial struct CreatedAt { }

[EricksonLopez.DomainPrimitives.DatePrimitiveAttribute(Kind = 2)]
public readonly partial struct LogTime { }

[EricksonLopez.DomainPrimitives.DatePrimitiveAttribute(Kind = 3)]
public readonly partial struct ScheduledAt { }
";
        var compilation = CreateCompilation(source);
        var generator = new DapperTypeHandlerGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));
        generatedSource.Should().Contain("(global::System.DateTime)global::System.Convert.ChangeType");
        generatedSource.Should().Contain("(global::System.TimeOnly)global::System.Convert.ChangeType");
        generatedSource.Should().Contain("(global::System.DateTimeOffset)global::System.Convert.ChangeType");
    }

    [Fact]
    public void Generator_WithSmartEnumGeneric_ShouldGenerateLongBackingType()
    {
        string source = @"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.SmartEnumAttribute<long>]
public readonly partial struct StatusLong { }
";
        var compilation = CreateCompilation(source);
        var generator = new DapperTypeHandlerGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));
        generatedSource.Should().Contain("(long)global::System.Convert.ChangeType");
    }

    [Fact]
    public void Generator_WithUnresolvedAttribute_DoesNotGenerateTypeHandler()
    {
        string source = @"
namespace TestNamespace;
[UnknownUnresolvedAttribute]
public readonly partial struct UnresolvedStruct { }
";
        var syntaxTrees = new[] { CSharpSyntaxTree.ParseText(source) };
        var compilation = CSharpCompilation.Create("compilation", syntaxTrees, null, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var generator = new DapperTypeHandlerGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        outputCompilation.SyntaxTrees.Count().Should().Be(1);
    }

    [Fact]
    public void GenerateTypeHandler_WithShortGuidAndDateOnly_GeneratesSpecificParsers()
    {
        var guidInfo = new PrimitiveInfo("MyCompany.Domain", "ShortGuidId", "Guid", isSmartEnum: false);
        var guidCode = DapperTypeHandlerGenerator.GenerateTypeHandler(guidInfo);
        guidCode.Should().Contain("if (value is global::System.Guid g)");

        var dateInfo = new PrimitiveInfo("MyCompany.Domain", "ShortDate", "DateOnly", isSmartEnum: false);
        var dateCode = DapperTypeHandlerGenerator.GenerateTypeHandler(dateInfo);
        dateCode.Should().Contain("global::System.DateOnly.FromDateTime(dt)");
    }

    [Fact]
    public void Generator_WithMoneyAttribute_ShouldGenerateDecimal()
    {
        string source = @"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.MoneyAttribute]
public readonly partial struct Price { }
";
        var compilation = CreateCompilation(source);
        var generator = new DapperTypeHandlerGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));
        generatedSource.Should().Contain("(decimal)global::System.Convert.ChangeType");
    }

    [Fact]
    public void Generator_WithClass_OrValueObject_OrNonPrimitive_ShouldNotGenerateTypeHandler()
    {
        string source = @"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.StringPrimitiveAttribute]
public class ClassNotStruct { }

[EricksonLopez.DomainPrimitives.ValueObjectAttribute]
public readonly partial record struct VoStruct { public int A { get; } }

public readonly partial struct NormalStruct { }

[System.Serializable]
public readonly partial struct OtherAttrStruct { }
";
        var compilation = CreateCompilation(source);
        var generator = new DapperTypeHandlerGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedTrees = outputCompilation.SyntaxTrees.Skip(2).ToList();
        generatedTrees.Should().BeEmpty();
    }

    [Theory]
    [InlineData("EmailAttribute")]
    [InlineData("PhoneAttribute")]
    [InlineData("UrlAttribute")]
    [InlineData("SlugAttribute")]
    [InlineData("CountryCodeAttribute")]
    [InlineData("LanguageCodeAttribute")]
    [InlineData("CurrencyCodeAttribute")]
    [InlineData("UsernameAttribute")]
    [InlineData("PasswordHashAttribute")]
    [InlineData("HexColorAttribute")]
    [InlineData("IPAddressAttribute")]
    [InlineData("MacAddressAttribute")]
    [InlineData("IBANAttribute")]
    [InlineData("ISBNAttribute")]
    [InlineData("VINAttribute")]
    [InlineData("LatitudeAttribute")]
    [InlineData("LongitudeAttribute")]
    [InlineData("AgeAttribute")]
    [InlineData("WeightAttribute")]
    [InlineData("HeightAttribute")]
    [InlineData("DistanceAttribute")]
    [InlineData("TemperatureAttribute")]
    [InlineData("ScoreAttribute")]
    [InlineData("QuantityAttribute")]
    [InlineData("PriceAttribute")]
    [InlineData("TaxRateAttribute")]
    [InlineData("DiscountAttribute")]
    [InlineData("RatingAttribute")]
    [InlineData("BirthDateAttribute")]
    [InlineData("ExpirationDateAttribute")]
    [InlineData("BusinessDateAttribute")]
    [InlineData("FiscalYearAttribute")]
    [InlineData("MonthAttribute")]
    [InlineData("QuarterAttribute")]
    [InlineData("WeekAttribute")]
    [InlineData("DateRangeAttribute")]
    [InlineData("TimeRangeAttribute")]
    public void Generator_WithShortcutAttributes_GeneratesTypeHandler(string attributeName)
    {
        string source = $@"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.{attributeName}]
public readonly partial struct TestPrimitive {{ }}
";
        var compilation = CreateCompilation(source);
        var generator = new DapperTypeHandlerGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));
        generatedSource.Should().Contain("class TestPrimitiveTypeHandler");
    }

    [Fact]
    public void DapperTypeHandlerGenerator_IsDomainPrimitiveAttribute_ValidatesAttributesCorrectly()
    {
        string source = @"
namespace EricksonLopez.DomainPrimitives
{
    public class DapperAttribute : System.Attribute { }
    public class EFCoreAttribute : System.Attribute { }
    public class DomainPrimitivesDefaultsAttribute : System.Attribute { }
    public class AspNetCoreAttribute : System.Attribute { }
    public class ValueObjectAttribute : System.Attribute { }
    public class StringPrimitiveAttribute : System.Attribute { }
}
namespace CustomNamespace
{
    public class StringPrimitiveAttribute : System.Attribute { }
}

[EricksonLopez.DomainPrimitives.StringPrimitive]
[EricksonLopez.DomainPrimitives.Dapper]
[EricksonLopez.DomainPrimitives.EFCore]
[EricksonLopez.DomainPrimitives.DomainPrimitivesDefaults]
[EricksonLopez.DomainPrimitives.AspNetCore]
[EricksonLopez.DomainPrimitives.ValueObject]
[CustomNamespace.StringPrimitive]
[System.Serializable]
public struct TestAttributesType { }
";
        var compilation = CreateCompilation(source);
        var typeSymbol = compilation.GetTypeByMetadataName("TestAttributesType")!;
        var attrs = typeSymbol.GetAttributes();

        var stringPrimAttr = attrs.First(a => a.AttributeClass?.Name == "StringPrimitiveAttribute" && a.AttributeClass.ContainingNamespace.Name == "DomainPrimitives");
        var dapperAttr = attrs.First(a => a.AttributeClass?.Name == "DapperAttribute");
        var efCoreAttr = attrs.First(a => a.AttributeClass?.Name == "EFCoreAttribute");
        var defaultsAttr = attrs.First(a => a.AttributeClass?.Name == "DomainPrimitivesDefaultsAttribute");
        var aspNetCoreAttr = attrs.First(a => a.AttributeClass?.Name == "AspNetCoreAttribute");
        var valueObjAttr = attrs.First(a => a.AttributeClass?.Name == "ValueObjectAttribute");
        var customAttr = attrs.First(a => a.AttributeClass?.ContainingNamespace.Name == "CustomNamespace");
        var serializableAttr = attrs.First(a => a.AttributeClass?.Name == "SerializableAttribute");

        DapperTypeHandlerGenerator.IsDomainPrimitiveAttribute(stringPrimAttr).Should().BeTrue();
        DapperTypeHandlerGenerator.IsDomainPrimitiveAttribute(dapperAttr).Should().BeFalse();
        DapperTypeHandlerGenerator.IsDomainPrimitiveAttribute(efCoreAttr).Should().BeFalse();
        DapperTypeHandlerGenerator.IsDomainPrimitiveAttribute(defaultsAttr).Should().BeFalse();
        DapperTypeHandlerGenerator.IsDomainPrimitiveAttribute(aspNetCoreAttr).Should().BeFalse();
        DapperTypeHandlerGenerator.IsDomainPrimitiveAttribute(valueObjAttr).Should().BeFalse();
        DapperTypeHandlerGenerator.IsDomainPrimitiveAttribute(customAttr).Should().BeFalse();
        DapperTypeHandlerGenerator.IsDomainPrimitiveAttribute(serializableAttr).Should().BeFalse();
    }

    [Fact]
    public void DapperTypeHandlerGenerator_Execute_DiscoversInterfaceAndConventionStrongIds()
    {
        string source = @"
namespace Domain.Common
{
    public interface IEntityId<TSelf> { }
    public interface IStrongId<TSelf, TValue> { }
}

namespace Domain.Ordering
{
    using Domain.Common;
    using System;

    public readonly record struct OrderId(Guid Value) : IEntityId<OrderId>;
    public readonly record struct CustomVendorId(string Value) : IStrongId<CustomVendorId, string>;
    // ProductCodeId has no static Create(int) method, so it is correctly excluded by the generator.
    // Convention-based discovery requires a Create(T) factory to ensure the generated TypeHandler compiles.
    public readonly record struct ProductCodeId(int Value);
}
";
        var compilation = CreateCompilation(source);
        var generator = new DapperTypeHandlerGenerator();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out var diagnostics);

        var runResult = driver.GetRunResult();
        runResult.GeneratedTrees.Should().NotBeEmpty();

        var generatedCode = string.Join("\n", runResult.GeneratedTrees.Select(t => t.ToString()));
        generatedCode.Should().Contain("OrderIdTypeHandler");
        generatedCode.Should().Contain("CustomVendorIdTypeHandler");
        // ProductCodeId is correctly NOT generated: it lacks a static Create(int) method.
        // The generator requires Create(T) to avoid emitting non-compilable TypeHandlers.
        generatedCode.Should().NotContain("ProductCodeIdTypeHandler");
        generatedCode.Should().Contain("SqlMapper.AddTypeHandler(new OrderIdTypeHandler());");
    }

    [Fact]
    public void Execute_DiscoversValueObjectConvention_WithResultReturningCreate()
    {
        string source = @"
namespace Domain.Common
{
    public readonly struct Result<T>
    {
        public bool IsFailure => false;
        public T Value => default!;
    }
}

namespace Domain.ValueObjects
{
    using Domain.Common;
    using System;

    public readonly partial record struct Rnc
    {
        public string Value { get; }
        private Rnc(string value) => Value = value;
        public static Result<Rnc> Create(string value) => default;
    }

    public readonly partial record struct PhoneNumber
    {
        public string Value { get; }
        private PhoneNumber(string value) => Value = value;
        public static Result<PhoneNumber> Create(string value) => default;
    }
}
";
        var compilation = CreateCompilation(source);
        var generator = new DapperTypeHandlerGenerator();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out var diagnostics);

        var runResult = driver.GetRunResult();
        var generatedCode = string.Join("\n", runResult.GeneratedTrees.Select(t => t.ToString()));

        generatedCode.Should().Contain("RncTypeHandler");
        generatedCode.Should().Contain("PhoneNumberTypeHandler");
        generatedCode.Should().Contain("SqlMapper.AddTypeHandler(new RncTypeHandler());");
        generatedCode.Should().Contain("SqlMapper.AddTypeHandler(new PhoneNumberTypeHandler());");
    }

    [Fact]
    public void Execute_DiscoversValueObjectConvention_InReferencedAssembly()
    {
        string domainSource = @"
namespace Domain.Common
{
    public readonly struct Result<T>
    {
        public bool IsFailure => false;
        public T Value => default!;
    }
}

namespace Domain.ValueObjects
{
    using Domain.Common;
    using System;

    public readonly partial record struct Rnc
    {
        public string Value { get; }
        private Rnc(string value) => Value = value;
        public static Result<Rnc> Create(string value) => default;
    }
}
";
        var references = AppDomain.CurrentDomain.GetAssemblies()
            .Where(a => !a.IsDynamic && !string.IsNullOrWhiteSpace(a.Location))
            .Select(a => MetadataReference.CreateFromFile(a.Location))
            .Cast<MetadataReference>()
            .ToArray();

        var domainCompilation = CSharpCompilation.Create("Domain",
            new[] { CSharpSyntaxTree.ParseText(domainSource) },
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        using var ms = new MemoryStream();
        var emitResult = domainCompilation.Emit(ms);
        emitResult.Success.Should().BeTrue();
        ms.Seek(0, SeekOrigin.Begin);
        var domainRef = MetadataReference.CreateFromStream(ms);

        string consumerSource = @"
namespace Dapper
{
    public static class SqlMapper {}
}
namespace Infrastructure
{
    public class Dummy { }
}
";
        var consumerCompilation = CSharpCompilation.Create("Infrastructure",
            new[] { CSharpSyntaxTree.ParseText(consumerSource) },
            references.Concat(new[] { domainRef }),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var generator = new DapperTypeHandlerGenerator();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);
        driver = driver.RunGeneratorsAndUpdateCompilation(consumerCompilation, out var outputCompilation, out var diagnostics);

        var runResult = driver.GetRunResult();
        var generatedCode = string.Join("\n", runResult.GeneratedTrees.Select(t => t.ToString()));

        generatedCode.Should().Contain("RncTypeHandler");
    }

    [Fact]
    public void Generator_WithNamespaceCollision_EmitsSafeNamespacePrefixedHandler()
    {
        string source = @"
namespace NS1
{
    [EricksonLopez.DomainPrimitives.DapperAttribute]
    [EricksonLopez.DomainPrimitives.StringPrimitiveAttribute]
    public readonly partial struct ProductId { }
}
namespace NS2
{
    [EricksonLopez.DomainPrimitives.DapperAttribute]
    [EricksonLopez.DomainPrimitives.StringPrimitiveAttribute]
    public readonly partial struct ProductId { }
}
";
        var compilation = CreateCompilation(source);
        var generator = new DapperTypeHandlerGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));
        generatedSource.Should().Contain("class ProductIdTypeHandler");
        generatedSource.Should().Contain("class NS2_ProductIdTypeHandler");
    }

    [Fact]
    public void Generator_WithIdConvention_WithoutCreateMethod_ShouldNotGenerateHandler()
    {
        string source = @"
namespace TestNamespace;
public readonly partial struct NoCreateId
{
    public string Value { get; }
    public NoCreateId(string value) => Value = value;
}
";
        var compilation = CreateCompilation(source);
        var generator = new DapperTypeHandlerGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedTrees = outputCompilation.SyntaxTrees.Skip(2).ToList();
        generatedTrees.Should().BeEmpty();
    }

    [Fact]
    public void Generator_WithScalarValueObjects_GeneratesHandlers()
    {
        string source = @"
namespace TestNamespace;
public readonly partial struct BirthDateVo
{
    public System.DateOnly Value { get; }
    public static BirthDateVo Create(System.DateOnly value) => default;
}
public readonly partial struct CreatedAtVo
{
    public System.DateTime Value { get; }
    public static CreatedAtVo Create(System.DateTime value) => default;
}
public readonly partial struct TimestampVo
{
    public System.DateTimeOffset Value { get; }
    public static TimestampVo Create(System.DateTimeOffset value) => default;
}
public readonly partial struct StartTimeVo
{
    public System.TimeOnly Value { get; }
    public static StartTimeVo Create(System.TimeOnly value) => default;
}
public readonly partial struct TokenVo
{
    public System.Guid Value { get; }
    public static TokenVo Create(System.Guid value) => default;
}
";
        var compilation = CreateCompilation(source);
        var generator = new DapperTypeHandlerGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));
        generatedSource.Should().Contain("class BirthDateVoTypeHandler");
        generatedSource.Should().Contain("class CreatedAtVoTypeHandler");
        generatedSource.Should().Contain("class TimestampVoTypeHandler");
        generatedSource.Should().Contain("class StartTimeVoTypeHandler");
        generatedSource.Should().Contain("class TokenVoTypeHandler");
    }

    [Fact]
    public void Generator_WithIdConvention_WithResultReturningCreate_ShouldGenerateResultHandlingCode()
    {
        string dummyResult = @"
namespace TestNamespace;
public readonly struct Result<T>
{
    public bool IsFailure => false;
    public T Value => default!;
    public Error Error => default;
}
public readonly struct Error { public string Description => """"; }
public readonly partial struct InvoiceId
{
    public string Value { get; }
    public static Result<InvoiceId> Create(string value) => default;
}
";
        var compilation = CreateCompilation(dummyResult);
        var generator = new DapperTypeHandlerGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));
        generatedSource.Should().Contain("class InvoiceIdTypeHandler");
        generatedSource.Should().Contain("var result = global::TestNamespace.InvoiceId.Create(raw);");
        generatedSource.Should().Contain("if (result.IsFailure)");
    }

    [Fact]
    public void Generator_WithGlobalNamespacePrimitive_GeneratesGlobalPrefix()
    {
        string source = @"
[EricksonLopez.DomainPrimitives.DapperAttribute]
[EricksonLopez.DomainPrimitives.StringPrimitiveAttribute]
public readonly partial struct RootId { }
";
        var compilation = CreateCompilation(source);
        var generator = new DapperTypeHandlerGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedTrees = outputCompilation.SyntaxTrees.Skip(2).ToList();
        var generatedSource = string.Join(Environment.NewLine, generatedTrees.Select(t => t.ToString()));
        generatedSource.Should().NotContain("using <global namespace>;");
        generatedSource.Should().Contain("internal sealed class RootIdTypeHandler : global::Dapper.SqlMapper.TypeHandler<global::RootId>");
    }

    [Fact]
    public void Generator_WithDuplicateTypeNameAcrossNamespaces_GeneratesUniqueClassNames()
    {
        string source = @"
namespace ModuleA
{
    [EricksonLopez.DomainPrimitives.DapperAttribute]
    [EricksonLopez.DomainPrimitives.StringPrimitiveAttribute]
    public readonly partial struct ProductId { }
}
namespace ModuleB
{
    [EricksonLopez.DomainPrimitives.DapperAttribute]
    [EricksonLopez.DomainPrimitives.StringPrimitiveAttribute]
    public readonly partial struct ProductId { }
}
";
        var compilation = CreateCompilation(source);
        var generator = new DapperTypeHandlerGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));
        generatedSource.Should().Contain("class ProductIdTypeHandler");
        generatedSource.Should().Contain("class ModuleB_ProductIdTypeHandler");
    }

    [Fact]
    public void Generator_WithDuplicateSymbolAcrossPartialDeclarations_HandlesDeduplication()
    {
        string source = @"
namespace ModuleA
{
    [EricksonLopez.DomainPrimitives.DapperAttribute]
    [EricksonLopez.DomainPrimitives.StringPrimitiveAttribute]
    public readonly partial struct AccountId { }

    [EricksonLopez.DomainPrimitives.DapperAttribute]
    public readonly partial struct AccountId { }
}
";
        var compilation = CreateCompilation(source);
        var generator = new DapperTypeHandlerGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedTrees = outputCompilation.SyntaxTrees.Skip(2).ToList();
        generatedTrees.Count(t => t.ToString().Contains("class AccountIdTypeHandler", StringComparison.Ordinal)).Should().Be(1);
    }

    [Fact]
    public void Generator_WithEntityIdWithoutValueProperty_DefaultsToGuidBacking()
    {
        string dummyEntityId = @"
namespace EricksonLopez.DomainPrimitives
{
    public interface IEntityId<TSelf> { }
}
namespace TestNamespace
{
    public readonly partial struct NoValEntityId : EricksonLopez.DomainPrimitives.IEntityId<NoValEntityId>
    {
    }
}
";
        var compilation = CreateCompilation(dummyEntityId);
        var generator = new DapperTypeHandlerGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));
        generatedSource.Should().Contain("class NoValEntityIdTypeHandler");
        generatedSource.Should().Contain("if (value is global::System.Guid g)");
    }

    [Fact]
    public void Generator_WithNonMatchingTypes_DoesNotGenerateHandlers()
    {
        string source = @"
namespace TestNamespace
{
    public struct MutableVo
    {
        public string Value { get; set; }
        public static MutableVo Create(string v) => default;
    }
    internal readonly struct InternalVo
    {
        public string Value { get; }
        public static InternalVo Create(string v) => default;
    }
    public class CustomPayload {}
    public readonly struct ComplexVo
    {
        public CustomPayload Value { get; }
        public static ComplexVo Create(CustomPayload v) => default;
    }
}
";
        var compilation = CreateCompilation(source);
        var generator = new DapperTypeHandlerGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedTrees = outputCompilation.SyntaxTrees.Skip(2).ToList();
        generatedTrees.Should().BeEmpty();
    }

    [Fact]
    public void Execute_WhenDapperSqlMapperIsNotReferenced_DoesNotEmitDapperSources()
    {
        string source = @"
namespace Domain.Common
{
    public interface IEntityId<TSelf> { }
}
namespace Domain.Ordering
{
    public readonly record struct OrderId(System.Guid Value) : Domain.Common.IEntityId<OrderId>
    {
        public static OrderId Create(System.Guid value) => new(value);
    }
}
";
        var references = AppDomain.CurrentDomain.GetAssemblies()
            .Where(a => !a.IsDynamic && !string.IsNullOrWhiteSpace(a.Location) && !a.GetName().Name!.StartsWith("Dapper", StringComparison.Ordinal))
            .Select(a => MetadataReference.CreateFromFile(a.Location))
            .Cast<MetadataReference>()
            .ToArray();

        var presentationCompilation = CSharpCompilation.Create(
            "Presentation",
            new[] { CSharpSyntaxTree.ParseText(source) },
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var generator = new DapperTypeHandlerGenerator();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);
        driver = driver.RunGenerators(presentationCompilation);

        driver.GetRunResult().GeneratedTrees.Should().BeEmpty();
    }

    [Fact]
    public void Execute_CrossAssembly_SkipsInternalTypesAndThirdPartyAssemblies_AndDetectsResultReturningEntityId()
    {
        string domainSource = @"
namespace Domain.Common
{
    public readonly struct Result<T>
    {
        public bool IsFailure => false;
        public T Value => default!;
    }
    public interface IEntityId<TSelf> { }
}
namespace Domain.Sales
{
    using Domain.Common;
    using System;

    public readonly record struct PublicSaleId(Guid Value) : IEntityId<PublicSaleId>
    {
        public static Result<PublicSaleId> Create(Guid value) => default;
    }

    internal readonly record struct InternalSaleId(Guid Value) : IEntityId<InternalSaleId>
    {
        public static InternalSaleId Create(Guid value) => new(value);
    }
}
";
        string platformSource = @"
namespace EricksonLopez.MultiTenancy
{
    public interface IEntityId<TSelf> { }
    public readonly record struct TenantId(System.Guid Value) : IEntityId<TenantId>
    {
        public static TenantId Create(System.Guid value) => new(value);
    }
}
";
        var references = Basic.Reference.Assemblies.Net80.References.All.ToArray();

        var domainComp = CSharpCompilation.Create("Domain", new[] { CSharpSyntaxTree.ParseText(domainSource) }, references, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using var domainMs = new MemoryStream();
        domainComp.Emit(domainMs).Success.Should().BeTrue();
        domainMs.Seek(0, SeekOrigin.Begin);

        var platformComp = CSharpCompilation.Create("EricksonLopez.MultiTenancy", new[] { CSharpSyntaxTree.ParseText(platformSource) }, references, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using var platformMs = new MemoryStream();
        platformComp.Emit(platformMs).Success.Should().BeTrue();
        platformMs.Seek(0, SeekOrigin.Begin);

        string infraSource = "namespace Dapper { public static class SqlMapper {} }";
        var infraComp = CSharpCompilation.Create(
            "Infrastructure",
            new[] { CSharpSyntaxTree.ParseText(infraSource) },
            references.Concat(new[] { MetadataReference.CreateFromStream(domainMs), MetadataReference.CreateFromStream(platformMs) }),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var generator = new DapperTypeHandlerGenerator();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);
        driver = driver.RunGenerators(infraComp);

        var generatedCode = string.Join("\n", driver.GetRunResult().GeneratedTrees.Select(t => t.ToString()));
        generatedCode.Should().Contain("PublicSaleIdTypeHandler");
        generatedCode.Should().Contain("PublicSaleId.Create(g).Value");
        generatedCode.Should().NotContain("InternalSaleIdTypeHandler");
        generatedCode.Should().NotContain("TenantIdTypeHandler");
    }

    [Theory]
    [InlineData("EricksonLopez.MultiTenancy", true)]
    [InlineData("Google.Protobuf", true)]
    [InlineData("Grpc.Net.Client", true)]
    [InlineData("Quartz", true)]
    [InlineData("BCrypt.Net-Next", true)]
    [InlineData("Fido2.Models", true)]
    [InlineData("Konscious.Security.Cryptography.Argon2", true)]
    [InlineData("Domain", false)]
    [InlineData("Enterprise.Domain", false)]
    [InlineData("Systematics.Domain", false)]
    [InlineData("Microsoftware.Core", false)]
    public void ShouldSkipReferencedAssembly_EvaluatesExpectedPrefixes(string assemblyName, bool expected)
    {
        DapperTypeHandlerGenerator.ShouldSkipReferencedAssembly(assemblyName).Should().Be(expected);
    }
}







