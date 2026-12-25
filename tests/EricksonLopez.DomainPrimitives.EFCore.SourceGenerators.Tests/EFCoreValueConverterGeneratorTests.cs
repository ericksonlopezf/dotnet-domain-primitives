// Copyright © Erickson Lopez. MIT License.
using System;
using System.Linq;
using AwesomeAssertions;
using EricksonLopez.DomainPrimitives.EFCore.SourceGenerators;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace EricksonLopez.DomainPrimitives.EFCore.SourceGenerators.Tests;

public class EFCoreValueConverterGeneratorTests
{
    private static Compilation CreateCompilation(string source)
    {
        string dummyAttributes = @"
namespace EricksonLopez.DomainPrimitives
{
    public class EFCoreAttribute : System.Attribute { }
    public class DomainPrimitivesDefaultsAttribute : System.Attribute { }
    public class ValueObjectAttribute : System.Attribute { }
    public class StringPrimitiveAttribute : System.Attribute { }
    public class StrongIdAttribute<T> : System.Attribute { }
    public class DatePrimitiveAttribute : System.Attribute { public int Kind { get; set; } }
    public class NumericPrimitiveAttribute<T> : System.Attribute { }
    public class PercentageAttribute : System.Attribute { }
    public class SmartEnumAttribute : System.Attribute { }
    public class SmartEnumAttribute<T> : System.Attribute { }
    public class MoneyAttribute : System.Attribute { }
}
namespace EricksonLopez.DomainPrimitives.Validation
{
    public class MaxLengthAttribute : System.Attribute { public MaxLengthAttribute() {} public MaxLengthAttribute(int max) {} }
    public class LengthAttribute : System.Attribute { public LengthAttribute(int min, int max) {} }
}
namespace System
{
    public struct DateOnly { public static DateOnly FromDateTime(DateTime dt) => default; }
    public struct DateTime {}
    public struct TimeOnly {}
    public struct DateTimeOffset {}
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
[EricksonLopez.DomainPrimitives.EFCoreAttribute]
[EricksonLopez.DomainPrimitives.StringPrimitiveAttribute]
public readonly partial struct NameId { }
";
        var compilation = CreateCompilation(source);
        var generator = new EFCoreValueConverterGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));
        generatedSource.Should().Contain("class NameIdValueConverter : global::Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<global::TestNamespace.NameId, string>");
        generatedSource.Should().Contain("global::TestNamespace.NameId.Create(provider)");
    }

    [Fact]
    public void Generator_WithGuidBackedPrimitive_ShouldGenerateCode()
    {
        string source = @"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.EFCoreAttribute]
[EricksonLopez.DomainPrimitives.StrongIdAttribute<System.Guid>]
public readonly partial struct UserGuid { }
";
        var compilation = CreateCompilation(source);
        var generator = new EFCoreValueConverterGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));
        generatedSource.Should().Contain("class UserGuidValueConverter : global::Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<global::TestNamespace.UserGuid, global::System.Guid>");
    }

    [Fact]
    public void Generator_WithDatePrimitive_ShouldGenerateCode()
    {
        string source = @"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.EFCoreAttribute]
[EricksonLopez.DomainPrimitives.DatePrimitiveAttribute]
public readonly partial struct BirthDate { }
";
        var compilation = CreateCompilation(source);
        var generator = new EFCoreValueConverterGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));
        generatedSource.Should().Contain("class BirthDateValueConverter : global::Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<global::TestNamespace.BirthDate, global::System.DateOnly>");
    }

    [Theory]
    [InlineData(1, "global::System.DateTime")]
    [InlineData(2, "global::System.DateTimeOffset")]
    [InlineData(3, "global::System.TimeOnly")]
    public void Generator_WithDatePrimitiveKinds_ShouldGenerateCorrectBackingType(int kind, string expectedType)
    {
        string source = $@"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.EFCoreAttribute]
[EricksonLopez.DomainPrimitives.DatePrimitiveAttribute(Kind = {kind})]
public readonly partial struct CustomDate {{ }}
";
        var compilation = CreateCompilation(source);
        var generator = new EFCoreValueConverterGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));
        generatedSource.Should().Contain($"class CustomDateValueConverter : global::Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<global::TestNamespace.CustomDate, {expectedType}>");
    }

    [Fact]
    public void Generator_WithSmartEnum_ShouldGenerateCode()
    {
        string source = @"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.EFCoreAttribute]
[EricksonLopez.DomainPrimitives.SmartEnumAttribute<string>]
public readonly partial struct Status { }
";
        var compilation = CreateCompilation(source);
        var generator = new EFCoreValueConverterGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));
        generatedSource.Should().Contain("class StatusValueConverter : global::Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<global::TestNamespace.Status, string>");
        generatedSource.Should().Contain("global::TestNamespace.Status.FromValue(provider)");
    }

    [Fact]
    public void Generator_WithNonGenericSmartEnum_ShouldGenerateIntConverter()
    {
        string source = @"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.EFCoreAttribute]
[EricksonLopez.DomainPrimitives.SmartEnumAttribute]
public readonly partial struct TypeCode { }
";
        var compilation = CreateCompilation(source);
        var generator = new EFCoreValueConverterGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));
        generatedSource.Should().Contain("class TypeCodeValueConverter : global::Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<global::TestNamespace.TypeCode, int>");
    }

    [Fact]
    public void Generator_WithMaxLength_ShouldGenerateConfig()
    {
        string source = @"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.EFCoreAttribute]
[EricksonLopez.DomainPrimitives.StringPrimitiveAttribute]
[EricksonLopez.DomainPrimitives.Validation.MaxLength(50)]
public readonly partial struct Name { }
";
        var compilation = CreateCompilation(source);
        var generator = new EFCoreValueConverterGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));
        generatedSource.Should().Contain("HaveMaxLength(50)");
    }

    [Fact]
    public void Generator_WithLength_ShouldGenerateConfig()
    {
        string source = @"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.EFCoreAttribute]
[EricksonLopez.DomainPrimitives.StringPrimitiveAttribute]
[EricksonLopez.DomainPrimitives.Validation.Length(10, 100)]
public readonly partial struct Summary { }
";
        var compilation = CreateCompilation(source);
        var generator = new EFCoreValueConverterGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));
        generatedSource.Should().Contain("HaveMaxLength(100)");
    }

    [Fact]
    public void Generator_WithMoney_ShouldGeneratePrecisionAndScale()
    {
        string source = @"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.EFCoreAttribute]
[EricksonLopez.DomainPrimitives.MoneyAttribute]
public readonly partial struct Price { }
";
        var compilation = CreateCompilation(source);
        var generator = new EFCoreValueConverterGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));
        generatedSource.Should().Contain("class PriceValueConverter : global::Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<global::TestNamespace.Price, decimal>");
        generatedSource.Should().Contain("HavePrecision(18, 4)");
    }

    [Fact]
    public void Generator_WithPercentage_ShouldGeneratePrecisionAndScale()
    {
        string source = @"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.EFCoreAttribute]
[EricksonLopez.DomainPrimitives.PercentageAttribute]
public readonly partial struct Discount { }
";
        var compilation = CreateCompilation(source);
        var generator = new EFCoreValueConverterGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));
        generatedSource.Should().Contain("class DiscountValueConverter : global::Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<global::TestNamespace.Discount, decimal>");
        generatedSource.Should().Contain("HavePrecision(7, 4)");
    }

    [Fact]
    public void Generator_WithNumericPrimitiveGeneric_ShouldGenerateValueConverter()
    {
        string source = @"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.NumericPrimitiveAttribute<long>]
public readonly partial struct ItemCount { }
";
        var compilation = CreateCompilation(source);
        var generator = new EFCoreValueConverterGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));
        generatedSource.Should().Contain("class ItemCountValueConverter : global::Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<global::TestNamespace.ItemCount, long>");
    }

    [Fact]
    public void Generator_WithSmartEnumGeneric_ShouldGenerateBackingType()
    {
        string source = @"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.SmartEnumAttribute<long>]
public readonly partial struct LongEnum { }
";
        var compilation = CreateCompilation(source);
        var generator = new EFCoreValueConverterGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));
        generatedSource.Should().Contain("class LongEnumValueConverter : global::Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<global::TestNamespace.LongEnum, long>");
    }

    [Fact]
    public void Generator_WithUnparameterizedMaxLength_DoesNotThrow()
    {
        string source = @"
namespace EricksonLopez.DomainPrimitives.Validation
{
    public class ParameterlessMaxLengthAttribute : System.Attribute { }
    public class CustomTwoArgAttribute : System.Attribute { public CustomTwoArgAttribute(int a, int b) {} }
}
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.StringPrimitive]
[EricksonLopez.DomainPrimitives.Validation.ParameterlessMaxLength]
[EricksonLopez.DomainPrimitives.Validation.CustomTwoArg(1, 2)]
public readonly partial struct CustomType { }
";
        var compilation = CreateCompilation(source);
        var generator = new EFCoreValueConverterGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));
        generatedSource.Should().Contain("class CustomTypeValueConverter : global::Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<global::TestNamespace.CustomType, string>");
        generatedSource.Should().NotContain("HaveMaxLength");
    }

    [Fact]
    public void Generator_WithParameterlessMaxLength_DoesNotThrowAndDoesNotSetMaxLength()
    {
        string source = @"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.StringPrimitive]
[EricksonLopez.DomainPrimitives.Validation.MaxLength]
public readonly partial struct NoArgMaxLengthString { }
";
        var compilation = CreateCompilation(source);
        var generator = new EFCoreValueConverterGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));
        generatedSource.Should().Contain("class NoArgMaxLengthStringValueConverter : global::Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<global::TestNamespace.NoArgMaxLengthString, string>");
        generatedSource.Should().NotContain("HaveMaxLength");
    }

    [Fact]
    public void GenerateExtensionsSource_WithPartialPrecisionOrScale_DoesNotEmitHavePrecision()
    {
        var primitives = new[]
        {
            new PrimitiveInfo("TestNamespace", "OnlyPrec", "decimal", false, null, 10, null),
            new PrimitiveInfo("TestNamespace", "OnlyScale", "decimal", false, null, null, 2)
        };
        var source = EFCoreValueConverterGenerator.GenerateExtensionsSource(primitives);
        source.Should().NotContain("HavePrecision");
    }

    [Fact]
    public void GenerateConverterSource_WithPrimitive_ProducesExactExpectedOutput()
    {
        var primitive = new PrimitiveInfo("TestNamespace", "CustomerId", "string", false, 50, null, null);
        var source = EFCoreValueConverterGenerator.GenerateConverterSource(primitive);
        var expected = @"// <auto-generated />
#nullable enable

namespace EricksonLopez.DomainPrimitives.EFCore.Generated;

/// <summary>
/// Provides an Entity Framework Core <see cref=""global::Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter{TModel, TProvider}""/> for the <c>CustomerId</c> domain primitive.
/// </summary>
[global::System.CodeDom.Compiler.GeneratedCode(""EricksonLopez.DomainPrimitives.EFCore.SourceGenerators"", ""4.0.0"")]
[global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public sealed class CustomerIdValueConverter : global::Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<global::TestNamespace.CustomerId, string>
{
    /// <summary>
    /// Initializes a new instance of the <see cref=""CustomerIdValueConverter""/> class with default mapping hints.
    /// </summary>
    public CustomerIdValueConverter() : this(null)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref=""CustomerIdValueConverter""/> class with optional <paramref name=""mappingHints""/>.
    /// </summary>
    /// <param name=""mappingHints"">Optional Entity Framework Core mapping hints for facet configuration.</param>
    public CustomerIdValueConverter(global::Microsoft.EntityFrameworkCore.Storage.ValueConversion.ConverterMappingHints? mappingHints)
        : base(
            model => model.Value,
            provider => global::TestNamespace.CustomerId.Create(provider),
            mappingHints)
    {
    }
}

/// <summary>
/// Provides an Entity Framework Core <see cref=""global::Microsoft.EntityFrameworkCore.ChangeTracking.ValueComparer{T}""/> for the <c>CustomerId</c> domain primitive.
/// </summary>
[global::System.CodeDom.Compiler.GeneratedCode(""EricksonLopez.DomainPrimitives.EFCore.SourceGenerators"", ""4.0.0"")]
[global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public sealed class CustomerIdValueComparer : global::Microsoft.EntityFrameworkCore.ChangeTracking.ValueComparer<global::TestNamespace.CustomerId>
{
    /// <summary>
    /// Initializes a new instance of the <see cref=""CustomerIdValueComparer""/> class.
    /// </summary>
    public CustomerIdValueComparer()
        : base(
            (left, right) => left.Equals(right),
            value => value.GetHashCode(),
            value => value)
    {
    }
}
";
        source.Replace("\r\n", "\n").Trim().Should().Be(expected.Replace("\r\n", "\n").Trim());
    }

    [Fact]
    public void GenerateConverterSource_WithSmartEnum_ProducesFromValueFactory()
    {
        var primitive = new PrimitiveInfo("TestNamespace", "UserRole", "int", true, null, null, null);
        var source = EFCoreValueConverterGenerator.GenerateConverterSource(primitive);
        source.Should().Contain("global::TestNamespace.UserRole.FromValue(provider)");
    }

    [Fact]
    public void GenerateExtensionsSource_WithAllConstraints_ProducesExactExpectedOutput()
    {
        var primitives = new[]
        {
            new PrimitiveInfo("TestNamespace", "Name", "string", false, 100, null, null),
            new PrimitiveInfo("TestNamespace", "Price", "decimal", false, null, 18, 4),
            new PrimitiveInfo("<global namespace>", "GlobalId", "string", false, null, null, null)
        };
        var source = EFCoreValueConverterGenerator.GenerateExtensionsSource(primitives);
        var expected = @"// <auto-generated />
#nullable enable
using global::Microsoft.EntityFrameworkCore;

namespace EricksonLopez.DomainPrimitives.EFCore.Generated;

/// <summary>
/// Provides extension methods for registering generated Entity Framework Core value converters and value comparers.
/// </summary>
[global::System.CodeDom.Compiler.GeneratedCode(""EricksonLopez.DomainPrimitives.EFCore.SourceGenerators"", ""4.0.0"")]
[global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public static class DomainPrimitivesEFCoreExtensions
{
    /// <summary>
    /// Configures all generated value converters, value comparers, maximum lengths, and numeric precision facets on <paramref name=""configurationBuilder""/>.
    /// Call this inside <c>DbContext.ConfigureConventions</c>.
    /// </summary>
    /// <param name=""configurationBuilder"">The <see cref=""global::Microsoft.EntityFrameworkCore.ModelConfigurationBuilder""/> to configure.</param>
    public static void ConfigureDomainPrimitives(this global::Microsoft.EntityFrameworkCore.ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<global::TestNamespace.Name>()
            .HaveConversion<NameValueConverter, NameValueComparer>()
            .HaveMaxLength(100)
            ;
        configurationBuilder.Properties<global::TestNamespace.Price>()
            .HaveConversion<PriceValueConverter, PriceValueComparer>()
            .HavePrecision(18, 4)
            ;
        configurationBuilder.Properties<global::GlobalId>()
            .HaveConversion<GlobalIdValueConverter, GlobalIdValueComparer>()
            ;
    }
}
";
        source.Replace("\r\n", "\n").Trim().Should().Be(expected.Replace("\r\n", "\n").Trim());
    }

    [Fact]
    public void Generator_WithOnlyEFCoreAttribute_DoesNotGenerateConverters()
    {
        string source = @"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.EFCoreAttribute]
public readonly partial struct OnlyEFCore { }
";
        var compilation = CreateCompilation(source);
        var generator = new EFCoreValueConverterGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        outputCompilation.SyntaxTrees.Count().Should().Be(2);
    }

    [Fact]
    public void Generator_WithOnlyDomainPrimitivesDefaultsAttribute_DoesNotGenerateConverters()
    {
        string source = @"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.DomainPrimitivesDefaultsAttribute]
public readonly partial struct OnlyDefaults { }
";
        var compilation = CreateCompilation(source);
        var generator = new EFCoreValueConverterGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        outputCompilation.SyntaxTrees.Count().Should().Be(2);
    }

    [Fact]
    public void Generator_WithValueObjectAttribute_DoesNotGenerateConverters()
    {
        string source = @"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.ValueObjectAttribute]
public readonly partial struct FullAddress { }
";
        var compilation = CreateCompilation(source);
        var generator = new EFCoreValueConverterGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        outputCompilation.SyntaxTrees.Count().Should().Be(2);
    }

    [Fact]
    public void Generator_WithClass_DoesNotGenerateConverters()
    {
        string source = @"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.StringPrimitiveAttribute]
public class ClassPrimitive { }
";
        var compilation = CreateCompilation(source);
        var generator = new EFCoreValueConverterGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        outputCompilation.SyntaxTrees.Count().Should().Be(2);
    }

    [Fact]
    public void Generator_WithRecordClass_DoesNotGenerateConverters()
    {
        string source = @"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.StringPrimitiveAttribute]
public record RecordClassPrimitive { }
";
        var compilation = CreateCompilation(source);
        var generator = new EFCoreValueConverterGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        outputCompilation.SyntaxTrees.Count().Should().Be(2);
    }

    [Fact]
    public void Generator_WithUnresolvedAttribute_DoesNotGenerateConverters()
    {
        string source = @"
namespace TestNamespace;
[UnknownUnresolvedAttribute]
public readonly partial struct UnresolvedStruct { }
";
        var syntaxTrees = new[] { CSharpSyntaxTree.ParseText(source) };
        var compilation = CSharpCompilation.Create("compilation", syntaxTrees, null, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var generator = new EFCoreValueConverterGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        outputCompilation.SyntaxTrees.Count().Should().Be(1);
    }

    [Fact]
    public void Generator_WithAttributeInDifferentNamespace_DoesNotGenerateConverters()
    {
        string source = @"
namespace OtherNamespace
{
    public class StringPrimitiveAttribute : System.Attribute { }
}
namespace TestNamespace;
[OtherNamespace.StringPrimitiveAttribute]
public readonly partial struct OtherNsStruct { }
";
        var compilation = CreateCompilation(source);
        var generator = new EFCoreValueConverterGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        outputCompilation.SyntaxTrees.Count().Should().Be(2);
    }

    [Fact]
    public void EFCoreValueConverterGenerator_IsDomainPrimitiveAttribute_ValidatesAttributesCorrectly()
    {
        string source = @"
namespace EricksonLopez.DomainPrimitives
{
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
        var efCoreAttr = attrs.First(a => a.AttributeClass?.Name == "EFCoreAttribute");
        var defaultsAttr = attrs.First(a => a.AttributeClass?.Name == "DomainPrimitivesDefaultsAttribute");
        var aspNetCoreAttr = attrs.First(a => a.AttributeClass?.Name == "AspNetCoreAttribute");
        var valueObjAttr = attrs.First(a => a.AttributeClass?.Name == "ValueObjectAttribute");
        var customAttr = attrs.First(a => a.AttributeClass?.ContainingNamespace.Name == "CustomNamespace");
        var serializableAttr = attrs.First(a => a.AttributeClass?.Name == "SerializableAttribute");

        EFCoreValueConverterGenerator.IsDomainPrimitiveAttribute(stringPrimAttr).Should().BeTrue();
        EFCoreValueConverterGenerator.IsDomainPrimitiveAttribute(efCoreAttr).Should().BeFalse();
        EFCoreValueConverterGenerator.IsDomainPrimitiveAttribute(defaultsAttr).Should().BeFalse();
        EFCoreValueConverterGenerator.IsDomainPrimitiveAttribute(aspNetCoreAttr).Should().BeFalse();
        EFCoreValueConverterGenerator.IsDomainPrimitiveAttribute(valueObjAttr).Should().BeFalse();
        EFCoreValueConverterGenerator.IsDomainPrimitiveAttribute(customAttr).Should().BeFalse();
        EFCoreValueConverterGenerator.IsDomainPrimitiveAttribute(serializableAttr).Should().BeFalse();
    }

    [Fact]
    public void Generator_WithDatePrimitiveKinds_GeneratesCorrectBackingTypes()
    {
        string source = @"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.DatePrimitive(Kind = 1)]
public readonly partial struct DtType { }

[EricksonLopez.DomainPrimitives.DatePrimitive(Kind = 2)]
public readonly partial struct ToType { }

[EricksonLopez.DomainPrimitives.DatePrimitive(Kind = 3)]
public readonly partial struct DtoType { }
";
        var compilation = CreateCompilation(source);
        var generator = new EFCoreValueConverterGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));
        generatedSource.Should().Contain("ValueConverter<global::TestNamespace.DtType, global::System.DateTime>");
        generatedSource.Should().Contain("ValueConverter<global::TestNamespace.ToType, global::System.DateTimeOffset>");
        generatedSource.Should().Contain("ValueConverter<global::TestNamespace.DtoType, global::System.TimeOnly>");
    }

    [Fact]
    public void Generator_WithLengthAttribute_CapturesMaxLength()
    {
        string source = @"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.StringPrimitive]
[EricksonLopez.DomainPrimitives.Validation.Length(5, 50)]
public readonly partial struct LengthBoundedString { }
";
        var compilation = CreateCompilation(source);
        var generator = new EFCoreValueConverterGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));
        generatedSource.Should().Contain("HaveMaxLength(50)");
    }

    [Fact]
    public void Generator_WithRealSystemGuidDecimalNumericAndValueObjectExclusion_CoversPrecisionAndGuidBranches()
    {
        var baseRefs = AppDomain.CurrentDomain.GetAssemblies()
            .Where(a => !a.IsDynamic && !string.IsNullOrWhiteSpace(a.Location))
            .Select(a => MetadataReference.CreateFromFile(a.Location))
            .Cast<MetadataReference>()
            .ToArray();

        string attrs = @"
namespace EricksonLopez.DomainPrimitives
{
    public class DomainPrimitivesDefaultsAttribute : System.Attribute { public int MaxLength { get; set; } }
    public class ValueObjectAttribute : System.Attribute { }
    public class StringPrimitiveAttribute : System.Attribute { }
    public class StrongIdAttribute<T> : System.Attribute { }
    public class NumericPrimitiveAttribute<T> : System.Attribute { }
}";
        string appSource = @"
[assembly: EricksonLopez.DomainPrimitives.DomainPrimitivesDefaults(MaxLength = 0)]
namespace TestNs
{
    [EricksonLopez.DomainPrimitives.StrongIdAttribute<System.Guid>]
    public readonly partial struct RealGuidId { }

    [EricksonLopez.DomainPrimitives.NumericPrimitiveAttribute<decimal>]
    public readonly partial struct DecimalAmount { }

    [EricksonLopez.DomainPrimitives.StrongIdAttribute<decimal>]
    public readonly partial struct DecimalStrongId { }

    [EricksonLopez.DomainPrimitives.NumericPrimitiveAttribute<int>]
    public readonly partial struct IntAmount { }

    [EricksonLopez.DomainPrimitives.StringPrimitiveAttribute]
    public readonly partial struct PlainText { }

    [EricksonLopez.DomainPrimitives.ValueObjectAttribute]
    [EricksonLopez.DomainPrimitives.StringPrimitiveAttribute]
    public readonly partial struct IgnoredBothVoAndString { }
}";
        var comp = CSharpCompilation.Create(
            "RealSystemTypesComp",
            new[] { CSharpSyntaxTree.ParseText(attrs), CSharpSyntaxTree.ParseText(appSource) },
            baseRefs,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var driver = CSharpGeneratorDriver.Create(new EFCoreValueConverterGenerator());
        driver.RunGeneratorsAndUpdateCompilation(comp, out var outComp, out _);
        var genTrees = outComp.SyntaxTrees.Skip(2).ToList();
        var all = string.Join(Environment.NewLine, genTrees.Select(t => t.ToString()));

        all.Should().Contain("ValueConverter<global::TestNs.RealGuidId, global::System.Guid>");
        all.Should().Contain("ValueConverter<global::TestNs.DecimalAmount, decimal>");
        all.Should().Contain("Properties<global::TestNs.DecimalAmount>()\r\n            .HaveConversion<DecimalAmountValueConverter, DecimalAmountValueComparer>()\r\n            .HavePrecision(18, 4)".Replace("\r\n", Environment.NewLine));
        all.Should().NotContain("Properties<global::TestNs.DecimalStrongId>()\r\n            .HaveConversion<DecimalStrongIdValueConverter, DecimalStrongIdValueComparer>()\r\n            .HavePrecision");
        all.Should().NotContain("Properties<global::TestNs.IntAmount>()\r\n            .HaveConversion<IntAmountValueConverter, IntAmountValueComparer>()\r\n            .HavePrecision");
        all.Should().NotContain("HaveMaxLength(0)");
        all.Should().NotContain("IgnoredBothVoAndString");
    }

    [Fact]
    public void Generator_WithAssemblyDefaultsExactLengthNumericNonDecimalAndDisambiguation_CoversAllBranches()
    {
        string source = @"
[assembly: EricksonLopez.DomainPrimitives.DomainPrimitivesDefaults(MaxLength = 128)]

namespace EricksonLopez.DomainPrimitives
{
    public class CountryCodeAttribute : System.Attribute { }
    public class DomainPrimitivesDefaultsAttribute : System.Attribute { public int MaxLength { get; set; } }
}
namespace EricksonLopez.DomainPrimitives.Validation
{
    public class ExactLengthAttribute : System.Attribute { public ExactLengthAttribute(int len) {} }
}
namespace CustomNs
{
    public class ValueObjectAttribute : System.Attribute { }
}
namespace NsA
{
    [EricksonLopez.DomainPrimitives.StringPrimitive]
    public readonly partial struct SharedNameId { }
}
namespace NsB
{
    [EricksonLopez.DomainPrimitives.StringPrimitive]
    public readonly partial struct SharedNameId { }
}
namespace TestNamespace
{
    [EricksonLopez.DomainPrimitives.StringPrimitive]
    [EricksonLopez.DomainPrimitives.Validation.ExactLength(8)]
    public readonly partial struct ExactCode { }

    [EricksonLopez.DomainPrimitives.CountryCode]
    public readonly partial struct CountryIso { }

    [EricksonLopez.DomainPrimitives.NumericPrimitiveAttribute<int>]
    public readonly partial struct NonDecimalNumeric { }

    [CustomNs.ValueObject]
    [EricksonLopez.DomainPrimitives.StringPrimitive]
    public readonly partial struct CustomVoString { }

    public class Outer
    {
        public class Inner
        {
            [EricksonLopez.DomainPrimitives.StringPrimitive]
            public readonly partial struct NestedPrim { }
        }
    }
}
[EricksonLopez.DomainPrimitives.StringPrimitive]
public readonly partial struct GlobalEFCorePrim { }
";
        var compilation = CreateCompilation(source);
        var generator = new EFCoreValueConverterGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generated = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));
        generated.Should().Contain("Properties<global::NsA.SharedNameId>()");
        generated.Should().Contain("HaveMaxLength(128)");
        generated.Should().Contain("Properties<global::NsB.SharedNameId>()");
        generated.Should().Contain("NsB_SharedNameIdValueConverter");
        generated.Should().Contain("HaveMaxLength(8)");
        generated.Should().Contain("HaveMaxLength(2)");
        generated.Should().Contain("ValueConverter<global::TestNamespace.NonDecimalNumeric, int>");
        generated.Should().NotContain("HavePrecision(18, 4)");
        generated.Should().Contain("Properties<global::TestNamespace.CustomVoString>()");
        generated.Should().Contain("ValueConverter<global::TestNamespace.Outer.Inner.NestedPrim, string>");
        generated.Should().Contain("ValueConverter<global::GlobalEFCorePrim, string>");
        generated.Should().Contain("Properties<global::GlobalEFCorePrim>()");
        generated.Should().NotContain("Properties<global::TestNamespace.NonDecimalNumeric>()\r\n            .HaveConversion<NonDecimalNumericValueConverter, NonDecimalNumericValueComparer>()\r\n            .HaveMaxLength".Replace("\r\n", Environment.NewLine));
        outputCompilation.SyntaxTrees.Select(t => t.FilePath).Should().Contain(p => p.EndsWith("Global_GlobalEFCorePrimValueConverter.g.cs", StringComparison.Ordinal));

        var customComparer = EFCoreValueConverterGenerator.GenerateConverterSource(
            new PrimitiveInfo("TestNs", "SimplePrim", "string", false, null, null, null, ""),
            "CustomNameOnly");
        customComparer.Should().Contain("class CustomNameOnlyComparer : global::Microsoft.EntityFrameworkCore.ChangeTracking.ValueComparer<global::TestNs.SimplePrim>");

        var globalCustom = EFCoreValueConverterGenerator.GenerateConverterSource(
            new PrimitiveInfo("<global namespace>", "GlobalPrim", "string", false, null, null, null, ""),
            "OtherConverter");
        globalCustom.Should().Contain("ValueConverter<global::GlobalPrim, string>");
    }

    [Fact]
    public void Generator_WithReferencedAssemblyAndEquatableSequence_GeneratesAllAndCaches()
    {
        var baseRefs = AppDomain.CurrentDomain.GetAssemblies()
            .Where(a => !a.IsDynamic && !string.IsNullOrWhiteSpace(a.Location))
            .Select(a => MetadataReference.CreateFromFile(a.Location))
            .Cast<MetadataReference>()
            .ToArray();

        string dpSource = @"
namespace EricksonLopez.DomainPrimitives
{
    public sealed class StringPrimitiveAttribute : System.Attribute { }
    public sealed class DapperAttribute : System.Attribute { }
    public sealed class OpenApiAttribute : System.Attribute { }
    public sealed class AspNetCoreAttribute : System.Attribute { }
}";
        var dpComp = CSharpCompilation.Create("EricksonLopez.DomainPrimitives", new[] { CSharpSyntaxTree.ParseText(dpSource) }, baseRefs, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using var dpMs = new System.IO.MemoryStream();
        dpComp.Emit(dpMs).Success.Should().BeTrue();
        var dpRef = MetadataReference.CreateFromImage(dpMs.ToArray());

        string absSource = "namespace EricksonLopez.DomainPrimitives { public sealed class EmailAttribute : System.Attribute { } }";
        var absComp = CSharpCompilation.Create("EricksonLopez.DomainPrimitives.Abstractions", new[] { CSharpSyntaxTree.ParseText(absSource) }, baseRefs, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using var absMs = new System.IO.MemoryStream();
        absComp.Emit(absMs).Success.Should().BeTrue();
        var absRef = MetadataReference.CreateFromImage(absMs.ToArray());

        string extSource = @"
namespace ExtNs.Sub
{
    [EricksonLopez.DomainPrimitives.StringPrimitive]
    public readonly partial struct ExtRefString { }
    public class Box { [EricksonLopez.DomainPrimitives.StringPrimitive] public readonly partial struct NestedExt { } }
    [EricksonLopez.DomainPrimitives.StringPrimitive]
    internal readonly partial struct InternalExt { }
    public readonly struct PlainExt { }
}";
        var extComp = CSharpCompilation.Create("ExtDomainLib", new[] { CSharpSyntaxTree.ParseText(extSource) }, baseRefs.Concat(new[] { dpRef }), new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using var extMs = new System.IO.MemoryStream();
        extComp.Emit(extMs).Success.Should().BeTrue();
        var extRef = MetadataReference.CreateFromImage(extMs.ToArray());

        var unrelatedComp = CSharpCompilation.Create("UnrelatedLib", new[] { CSharpSyntaxTree.ParseText("namespace U { public struct S {} }") }, baseRefs, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using var unMs = new System.IO.MemoryStream();
        unrelatedComp.Emit(unMs).Success.Should().BeTrue();
        var unRef = MetadataReference.CreateFromImage(unMs.ToArray());

        string appSource = @"
namespace AppNs;
[EricksonLopez.DomainPrimitives.Dapper]
[EricksonLopez.DomainPrimitives.OpenApi]
[EricksonLopez.DomainPrimitives.AspNetCore]
public readonly struct AdapterOnly { }

[EricksonLopez.DomainPrimitives.StringPrimitive]
public readonly partial struct LocalAppString { }
";
        var appComp = CSharpCompilation.Create("App", new[] { CSharpSyntaxTree.ParseText(appSource) }, baseRefs.Concat(new[] { dpRef, extRef, unRef }), new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var driver = CSharpGeneratorDriver.Create(new[] { new EFCoreValueConverterGenerator().AsSourceGenerator() }, driverOptions: new GeneratorDriverOptions(default, trackIncrementalGeneratorSteps: true));
        var run1 = driver.RunGenerators(appComp);
        var genText = string.Join(Environment.NewLine, run1.GetRunResult().GeneratedTrees.Select(t => t.ToString()));

        genText.Should().Contain("Properties<global::ExtNs.Sub.ExtRefString>()");
        genText.Should().Contain("Properties<global::ExtNs.Sub.Box.NestedExt>()");
        genText.Should().Contain("Properties<global::AppNs.LocalAppString>()");
        genText.Should().NotContain("InternalExt");
        genText.Should().NotContain("PlainExt");
        genText.Should().NotContain("AdapterOnly");

        var run2 = run1.RunGenerators(appComp.AddSyntaxTrees(CSharpSyntaxTree.ParseText("namespace AppNs { public class Unused {} }")));
        run2.GetRunResult().Results.Single().TrackedOutputSteps.Values.SelectMany(s => s).SelectMany(o => o.Outputs)
            .Should().Contain(o => o.Reason == IncrementalStepRunReason.Cached);

        EricksonLopez.DomainPrimitives.Internal.GeneratorAssemblyHelpers.ReferencesDomainPrimitives(dpComp.Assembly).Should().BeTrue();
        EricksonLopez.DomainPrimitives.Internal.GeneratorAssemblyHelpers.ReferencesDomainPrimitives(absComp.Assembly).Should().BeTrue();
        var absConsumer = CSharpCompilation.Create("AbsConsumer", Array.Empty<SyntaxTree>(), baseRefs.Concat(new[] { absRef }), new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        EricksonLopez.DomainPrimitives.Internal.GeneratorAssemblyHelpers.ReferencesDomainPrimitives(absConsumer.Assembly).Should().BeTrue();
        EricksonLopez.DomainPrimitives.Internal.GeneratorAssemblyHelpers.ReferencesDomainPrimitives(unrelatedComp.Assembly).Should().BeFalse();

        var p1 = new PrimitiveInfo("Ns", "A", "string", false, null, null, null, "");
        var p2 = new PrimitiveInfo("Ns", "B", "string", false, null, null, null, "");
        var seq1 = new EricksonLopez.DomainPrimitives.Internal.EquatableSequence<PrimitiveInfo>(System.Collections.Immutable.ImmutableArray.Create(p1, p2));
        var seq2 = new EricksonLopez.DomainPrimitives.Internal.EquatableSequence<PrimitiveInfo>(System.Collections.Immutable.ImmutableArray.Create(p1, p2));
        var seqDiff = new EricksonLopez.DomainPrimitives.Internal.EquatableSequence<PrimitiveInfo>(System.Collections.Immutable.ImmutableArray.Create(p1));
        var seqEmpty = new EricksonLopez.DomainPrimitives.Internal.EquatableSequence<PrimitiveInfo>(default);

        seqEmpty.IsEmpty.Should().BeTrue();
        seqEmpty.Values.IsEmpty.Should().BeTrue();
        default(EricksonLopez.DomainPrimitives.Internal.EquatableSequence<PrimitiveInfo>).Values.IsEmpty.Should().BeTrue();
        seq1.Count.Should().Be(2);
        seq1[0].Should().Be(p1);
        seq1.Equals(seq2).Should().BeTrue();
        seq1.Equals((object)seq2).Should().BeTrue();
        seq1.Equals((object)seqDiff).Should().BeFalse();
        seq1.Equals("x").Should().BeFalse();
        seq1.Equals(seqDiff).Should().BeFalse();
        seq1.Equals(new EricksonLopez.DomainPrimitives.Internal.EquatableSequence<PrimitiveInfo>(System.Collections.Immutable.ImmutableArray.Create(p1, new PrimitiveInfo("Ns", "C", "string", false, null, null, null, "")))).Should().BeFalse();
        seq1.GetHashCode().Should().Be(unchecked((((17 * 31) + p1.GetHashCode()) * 31) + p2.GetHashCode()));
        var list = new System.Collections.Generic.List<PrimitiveInfo>();
        foreach (var item in (System.Collections.IEnumerable)seq1) list.Add((PrimitiveInfo)item);
        list.Should().Equal(p1, p2);
    }
}




