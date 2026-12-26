// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Linq;
using AwesomeAssertions;
using EricksonLopez.DomainPrimitives.OpenApi.SourceGenerators;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace EricksonLopez.DomainPrimitives.OpenApi.SourceGenerators.Tests;

public class OpenApiSchemaFilterGeneratorTests
{
    private static CSharpParseOptions ParseOptions => new CSharpParseOptions(LanguageVersion.CSharp11);

    private static Compilation CreateCompilation(string source)
    {
        string dummyAttributes = @"
namespace EricksonLopez.DomainPrimitives
{
    public class JsonAttribute : System.Attribute { }
    public class MapsterAttribute : System.Attribute { }
    public class OpenApiAttribute : System.Attribute { }
    public class StringPrimitiveAttribute : System.Attribute { }
    public class ValueObjectAttribute : System.Attribute { }
    public class NumericPrimitiveAttribute<T> : System.Attribute { }

public class AgeAttribute : System.Attribute { }
public class BirthDateAttribute : System.Attribute { }
public class BusinessDateAttribute : System.Attribute { }
public class CountryCodeAttribute : System.Attribute { }
public class CurrencyCodeAttribute : System.Attribute { }
public class DatePrimitiveAttribute : System.Attribute { public int Kind { get; set; } }
public class DateRangeAttribute : System.Attribute { }
public class DiscountAttribute : System.Attribute { }
public class DistanceAttribute : System.Attribute { }
public class EmailAttribute : System.Attribute { }
public class ExpirationDateAttribute : System.Attribute { }
public class FiscalYearAttribute : System.Attribute { }
public class HeightAttribute : System.Attribute { }
public class HexColorAttribute : System.Attribute { }
public class LanguageCodeAttribute : System.Attribute { }
public class LatitudeAttribute : System.Attribute { }
public class LongitudeAttribute : System.Attribute { }
public class MoneyAttribute : System.Attribute { }
public class MonthAttribute : System.Attribute { }
public class PasswordHashAttribute : System.Attribute { }
public class PercentageAttribute : System.Attribute { }
public class PhoneAttribute : System.Attribute { }
public class PriceAttribute : System.Attribute { }
public class QuantityAttribute : System.Attribute { }
public class QuarterAttribute : System.Attribute { }
public class RatingAttribute : System.Attribute { }
public class ScoreAttribute : System.Attribute { }
public class SlugAttribute : System.Attribute { }
public class SmartEnumAttribute : System.Attribute { }
public class SmartEnumAttribute<T> : System.Attribute { }
public class StrongIdAttribute<T> : System.Attribute { }
public class TaxRateAttribute : System.Attribute { }
public class TemperatureAttribute : System.Attribute { }
public class TimeRangeAttribute : System.Attribute { }
public class UrlAttribute : System.Attribute { }
public class UsernameAttribute : System.Attribute { }
public class WeekAttribute : System.Attribute { }
public class WeightAttribute : System.Attribute { }

}
namespace System
{
    public struct Guid {}
    public struct DateTime {}
    public struct DateTimeOffset {}
    public struct TimeOnly {}
    public struct DateOnly { public static DateOnly FromDateTime(DateTime dt) => default; }
}
";
        var syntaxTrees = new[] {
            CSharpSyntaxTree.ParseText(source, ParseOptions),
            CSharpSyntaxTree.ParseText(dummyAttributes, ParseOptions)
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
    public void Generator_WithNumericPrimitiveAndMoneyAndPercentage_GeneratesCorrectSchemas()
    {
        string source = @"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.NumericPrimitiveAttribute<decimal>]
public readonly partial struct CustomNumeric { }

[EricksonLopez.DomainPrimitives.MoneyAttribute]
public readonly partial struct CustomMoney { }

[EricksonLopez.DomainPrimitives.PercentageAttribute]
public readonly partial struct CustomPercentage { }
";
        var compilation = CreateCompilation(source);
        var generator = new OpenApiSchemaFilterGenerator();
        var driver = CSharpGeneratorDriver.Create(new[] { generator.AsSourceGenerator() }, parseOptions: ParseOptions);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));

        generatedSource.Should().Contain("typeof(global::TestNamespace.CustomNumeric), schema =>\n            {\n                schema.Type = \"number\";\n            }".Replace("\n", Environment.NewLine));
        generatedSource.Should().Contain("typeof(global::TestNamespace.CustomMoney), schema =>\n            {\n                schema.Type = \"number\";\n                schema.Format = \"double\";\n                schema.Minimum = 0m;\n            }".Replace("\n", Environment.NewLine));
        generatedSource.Should().Contain("typeof(global::TestNamespace.CustomPercentage), schema =>\n            {\n                schema.Type = \"number\";\n                schema.Minimum = 0m;\n                schema.Maximum = 100m;\n            }".Replace("\n", Environment.NewLine));
    }

    [Fact]
    public void Generator_WithDatePrimitives_GeneratesStringWithDateFormat()
    {
        string source = @"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.DatePrimitiveAttribute]
public readonly partial struct CustomDate { }

[EricksonLopez.DomainPrimitives.BirthDateAttribute]
public readonly partial struct CustomBirthDate { }

[EricksonLopez.DomainPrimitives.ExpirationDateAttribute]
public readonly partial struct CustomExpDate { }
";
        var compilation = CreateCompilation(source);
        var generator = new OpenApiSchemaFilterGenerator();
        var driver = CSharpGeneratorDriver.Create(new[] { generator.AsSourceGenerator() }, parseOptions: ParseOptions);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));

        generatedSource.Should().Contain("typeof(global::TestNamespace.CustomDate), schema =>\n            {\n                schema.Type = \"string\";\n                schema.Format = \"date\";\n            }".Replace("\n", Environment.NewLine));
        generatedSource.Should().Contain("typeof(global::TestNamespace.CustomBirthDate), schema =>\n            {\n                schema.Type = \"string\";\n                schema.Format = \"date\";\n            }".Replace("\n", Environment.NewLine));
        generatedSource.Should().Contain("typeof(global::TestNamespace.CustomExpDate), schema =>\n            {\n                schema.Type = \"string\";\n                schema.Format = \"date\";\n            }".Replace("\n", Environment.NewLine));
    }

    [Fact]
    public void Generator_WithStrongIds_GeneratesUuidOrInteger()
    {
        string source = @"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.StrongIdAttribute<Guid>]
public readonly partial struct GuidId { }

[EricksonLopez.DomainPrimitives.StrongIdAttribute<int>]
public readonly partial struct IntId { }

[EricksonLopez.DomainPrimitives.StrongIdAttribute<long>]
public readonly partial struct LongId { }

[EricksonLopez.DomainPrimitives.StrongIdAttribute<string>]
public readonly partial struct StringId { }
";
        var compilation = CreateCompilation(source);
        var generator = new OpenApiSchemaFilterGenerator();
        var driver = CSharpGeneratorDriver.Create(new[] { generator.AsSourceGenerator() }, parseOptions: ParseOptions);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));

        generatedSource.Should().Contain("typeof(global::TestNamespace.GuidId), schema =>\n            {\n                schema.Type = \"string\";\n                schema.Format = \"uuid\";\n            }".Replace("\n", Environment.NewLine));
        generatedSource.Should().Contain("typeof(global::TestNamespace.IntId), schema =>\n            {\n                schema.Type = \"integer\";\n            }".Replace("\n", Environment.NewLine));
        generatedSource.Should().Contain("typeof(global::TestNamespace.LongId), schema =>\n            {\n                schema.Type = \"integer\";\n                schema.Format = \"int64\";\n            }".Replace("\n", Environment.NewLine));
        generatedSource.Should().Contain("typeof(global::TestNamespace.StringId), schema =>\n            {\n                schema.Type = \"string\";\n            }".Replace("\n", Environment.NewLine));
    }

    [Fact]
    public void Generator_WithEmailAndUrl_GeneratesEmailAndUriFormats()
    {
        string source = @"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.EmailAttribute]
public readonly partial struct CustomEmail { }

[EricksonLopez.DomainPrimitives.UrlAttribute]
public readonly partial struct CustomUrl { }
";
        var compilation = CreateCompilation(source);
        var generator = new OpenApiSchemaFilterGenerator();
        var driver = CSharpGeneratorDriver.Create(new[] { generator.AsSourceGenerator() }, parseOptions: ParseOptions);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));

        generatedSource.Should().Contain("typeof(global::TestNamespace.CustomEmail), schema =>");
        generatedSource.Should().Contain("schema.Format = \"email\";");
        generatedSource.Should().Contain("schema.MaxLength = 254;");
        generatedSource.Should().Contain("typeof(global::TestNamespace.CustomUrl), schema =>");
        generatedSource.Should().Contain("schema.Format = \"uri\";");
        generatedSource.Should().Contain("schema.MaxLength = 2048;");
    }

    [Fact]
    public void Generator_WithSmartEnums_GeneratesIntegerOrStringEnums()
    {
        string source = @"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.SmartEnumAttribute<int>]
public readonly partial struct IntSmartEnum { }

[EricksonLopez.DomainPrimitives.SmartEnumAttribute<long>]
public readonly partial struct LongSmartEnum { }

[EricksonLopez.DomainPrimitives.SmartEnumAttribute<string>]
public readonly partial struct StringSmartEnum { }

[EricksonLopez.DomainPrimitives.SmartEnumAttribute]
public readonly partial struct NonGenericSmartEnum { }
";
        var compilation = CreateCompilation(source);
        var generator = new OpenApiSchemaFilterGenerator();
        var driver = CSharpGeneratorDriver.Create(new[] { generator.AsSourceGenerator() }, parseOptions: ParseOptions);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));

        generatedSource.Should().Contain("typeof(global::TestNamespace.IntSmartEnum), schema =>\n            {\n                schema.Type = \"integer\";\n                schema.Enum = new global::System.Collections.Generic.List<global::Microsoft.OpenApi.Any.IOpenApiAny>();\n                foreach (var item in global::TestNamespace.IntSmartEnum.All)\n                {\n                    schema.Enum.Add(new global::Microsoft.OpenApi.Any.OpenApiInteger((int)global::System.Convert.ChangeType(item.Value, typeof(int), global::System.Globalization.CultureInfo.InvariantCulture)));\n                }\n            }".Replace("\n", Environment.NewLine));
        generatedSource.Should().Contain("typeof(global::TestNamespace.LongSmartEnum), schema =>\n            {\n                schema.Type = \"integer\";\n                schema.Format = \"int64\";\n                schema.Enum = new global::System.Collections.Generic.List<global::Microsoft.OpenApi.Any.IOpenApiAny>();\n                foreach (var item in global::TestNamespace.LongSmartEnum.All)\n                {\n                    schema.Enum.Add(new global::Microsoft.OpenApi.Any.OpenApiLong((long)global::System.Convert.ChangeType(item.Value, typeof(long), global::System.Globalization.CultureInfo.InvariantCulture)));\n                }\n            }".Replace("\n", Environment.NewLine));
        generatedSource.Should().Contain("typeof(global::TestNamespace.StringSmartEnum), schema =>\n            {\n                schema.Type = \"string\";\n                schema.Enum = new global::System.Collections.Generic.List<global::Microsoft.OpenApi.Any.IOpenApiAny>();\n                foreach (var item in global::TestNamespace.StringSmartEnum.All)\n                {\n                    schema.Enum.Add(new global::Microsoft.OpenApi.Any.OpenApiString(item.Value?.ToString() ?? item.Name));\n                }\n            }".Replace("\n", Environment.NewLine));
        generatedSource.Should().Contain("typeof(global::TestNamespace.NonGenericSmartEnum), schema =>\n            {\n                schema.Type = \"integer\";\n                schema.Enum = new global::System.Collections.Generic.List<global::Microsoft.OpenApi.Any.IOpenApiAny>();\n                foreach (var item in global::TestNamespace.NonGenericSmartEnum.All)\n                {\n                    schema.Enum.Add(new global::Microsoft.OpenApi.Any.OpenApiInteger((int)global::System.Convert.ChangeType(item.Value, typeof(int), global::System.Globalization.CultureInfo.InvariantCulture)));\n                }\n            }".Replace("\n", Environment.NewLine));
    }

    [Fact]
    public void Generator_WithGuidStrongId_StringSmartEnum_AndGlobalNamespace_GeneratesExpectedOpenApiTypes()
    {
        string source = @"
[EricksonLopez.DomainPrimitives.StrongIdAttribute<Guid>]
public readonly partial struct GuidStrongId { }

[EricksonLopez.DomainPrimitives.SmartEnumAttribute<string>]
public readonly partial struct StringSmartEnum { }

[EricksonLopez.DomainPrimitives.StringPrimitiveAttribute]
public readonly partial struct GlobalStringPrimitive { }

[EricksonLopez.DomainPrimitives.StringPrimitiveAttribute]
public class ClassWithAttribute { }

public readonly partial struct PlainStructWithoutAttributes { }
";
        var compilation = CreateCompilation(source);
        var generator = new OpenApiSchemaFilterGenerator();
        var driver = CSharpGeneratorDriver.Create(new[] { generator.AsSourceGenerator() }, parseOptions: ParseOptions);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));

        generatedSource.Should().Contain("uuid");
        generatedSource.Should().Contain("global::Microsoft.OpenApi.Any.OpenApiString(item.Value?.ToString() ?? item.Name)");
        generatedSource.Should().Contain("typeof(global::GuidStrongId)");
        generatedSource.Should().Contain("typeof(global::StringSmartEnum)");
        generatedSource.Should().Contain("typeof(global::GlobalStringPrimitive)");
    }

    [Fact]
    public void Generator_WhenNoDomainPrimitivesFound_DoesNotGenerateSource()
    {
        string source = @"
namespace TestNamespace;
public class RegularClass { }
public struct RegularStruct { }
";
        var compilation = CreateCompilation(source);
        var generator = new OpenApiSchemaFilterGenerator();
        var driver = CSharpGeneratorDriver.Create(new[] { generator.AsSourceGenerator() }, parseOptions: ParseOptions);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedTrees = outputCompilation.SyntaxTrees.Skip(2).ToList();
        generatedTrees.Should().BeEmpty();
    }

    [Fact]
    public void GenerateSchemaFilterSource_WithPrimitivesAndSmartEnums_ProducesExactCode()
    {
        var primitives = new[]
        {
            new PrimitiveInfo("TestNamespace", "CustomerId", "string", "uuid", false),
            new PrimitiveInfo("TestNamespace", "Price", "number", "double", false),
            new PrimitiveInfo("TestNamespace", "CreatedAt", "string", "date", false),
            new PrimitiveInfo("TestNamespace", "IntStatus", "integer", "", true),
            new PrimitiveInfo("TestNamespace", "StringStatus", "string", "", true),
            new PrimitiveInfo("<global namespace>", "GlobalId", "string", "", false)
        };

        var source = OpenApiSchemaFilterGenerator.GenerateSchemaFilterSource(primitives);
        var expected = @"// <auto-generated />
#nullable enable

namespace EricksonLopez.DomainPrimitives.OpenApi.Generated;

/// <summary>
/// Maps domain primitives to their OpenAPI schema types, lengths, patterns, bounds, and enum values without reflection.
/// </summary>
[global::System.CodeDom.Compiler.GeneratedCode(""EricksonLopez.DomainPrimitives.OpenApi.SourceGenerators"", ""4.0.0"")]
[global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class DomainPrimitivesSchemaFilter : global::Swashbuckle.AspNetCore.SwaggerGen.ISchemaFilter
{
    private readonly global::System.Collections.Generic.Dictionary<global::System.Type, global::System.Action<global::Microsoft.OpenApi.Models.OpenApiSchema>> _schemaConfigs = new()
    {
        { typeof(global::TestNamespace.CustomerId), schema =>
            {
                schema.Type = ""string"";
                schema.Format = ""uuid"";
            }
        },
        { typeof(global::TestNamespace.Price), schema =>
            {
                schema.Type = ""number"";
                schema.Format = ""double"";
            }
        },
        { typeof(global::TestNamespace.CreatedAt), schema =>
            {
                schema.Type = ""string"";
                schema.Format = ""date"";
            }
        },
        { typeof(global::TestNamespace.IntStatus), schema =>
            {
                schema.Type = ""integer"";
                schema.Enum = new global::System.Collections.Generic.List<global::Microsoft.OpenApi.Any.IOpenApiAny>();
                foreach (var item in global::TestNamespace.IntStatus.All)
                {
                    schema.Enum.Add(new global::Microsoft.OpenApi.Any.OpenApiInteger((int)global::System.Convert.ChangeType(item.Value, typeof(int), global::System.Globalization.CultureInfo.InvariantCulture)));
                }
            }
        },
        { typeof(global::TestNamespace.StringStatus), schema =>
            {
                schema.Type = ""string"";
                schema.Enum = new global::System.Collections.Generic.List<global::Microsoft.OpenApi.Any.IOpenApiAny>();
                foreach (var item in global::TestNamespace.StringStatus.All)
                {
                    schema.Enum.Add(new global::Microsoft.OpenApi.Any.OpenApiString(item.Value?.ToString() ?? item.Name));
                }
            }
        },
        { typeof(global::GlobalId), schema =>
            {
                schema.Type = ""string"";
            }
        },
    };

    /// <summary>
    /// Applies domain primitive schema metadata to <paramref name=""schema""/> for the target CLR type.
    /// </summary>
    /// <param name=""schema"">The <see cref=""global::Microsoft.OpenApi.Models.OpenApiSchema""/> to configure.</param>
    /// <param name=""context"">The Swashbuckle <see cref=""global::Swashbuckle.AspNetCore.SwaggerGen.SchemaFilterContext""/> providing the target CLR type.</param>
    public void Apply(global::Microsoft.OpenApi.Models.OpenApiSchema schema, global::Swashbuckle.AspNetCore.SwaggerGen.SchemaFilterContext context)
    {
        var targetType = global::System.Nullable.GetUnderlyingType(context.Type) ?? context.Type;
        if (_schemaConfigs.TryGetValue(targetType, out var configAction))
        {
            schema.Properties?.Clear();
            schema.Required?.Clear();
            configAction(schema);
        }
    }
}
";
        source.Replace("\r\n", "\n").Trim().Should().Be(expected.Replace("\r\n", "\n").Trim());
    }

    [Fact]
    public void OpenApiSchemaFilterGenerator_IsDomainPrimitiveAttribute_ValidatesAttributesCorrectly()
    {
        string source = @"
namespace EricksonLopez.DomainPrimitives
{
    public class OpenApiAttribute : System.Attribute { }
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
[EricksonLopez.DomainPrimitives.OpenApi]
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
        var openApiAttr = attrs.First(a => a.AttributeClass?.Name == "OpenApiAttribute");
        var dapperAttr = attrs.First(a => a.AttributeClass?.Name == "DapperAttribute");
        var efCoreAttr = attrs.First(a => a.AttributeClass?.Name == "EFCoreAttribute");
        var defaultsAttr = attrs.First(a => a.AttributeClass?.Name == "DomainPrimitivesDefaultsAttribute");
        var aspNetCoreAttr = attrs.First(a => a.AttributeClass?.Name == "AspNetCoreAttribute");
        var valueObjAttr = attrs.First(a => a.AttributeClass?.Name == "ValueObjectAttribute");
        var customAttr = attrs.First(a => a.AttributeClass?.ContainingNamespace.Name == "CustomNamespace");
        var serializableAttr = attrs.First(a => a.AttributeClass?.Name == "SerializableAttribute");

        OpenApiSchemaFilterGenerator.IsDomainPrimitiveAttribute(stringPrimAttr).Should().BeTrue();
        OpenApiSchemaFilterGenerator.IsDomainPrimitiveAttribute(openApiAttr).Should().BeFalse();
        OpenApiSchemaFilterGenerator.IsDomainPrimitiveAttribute(dapperAttr).Should().BeFalse();
        OpenApiSchemaFilterGenerator.IsDomainPrimitiveAttribute(efCoreAttr).Should().BeFalse();
        OpenApiSchemaFilterGenerator.IsDomainPrimitiveAttribute(defaultsAttr).Should().BeFalse();
        OpenApiSchemaFilterGenerator.IsDomainPrimitiveAttribute(aspNetCoreAttr).Should().BeFalse();
        OpenApiSchemaFilterGenerator.IsDomainPrimitiveAttribute(valueObjAttr).Should().BeFalse();
        OpenApiSchemaFilterGenerator.IsDomainPrimitiveAttribute(customAttr).Should().BeFalse();
        OpenApiSchemaFilterGenerator.IsDomainPrimitiveAttribute(serializableAttr).Should().BeFalse();
    }

    [Fact]
    public void PrimitiveInfo_EqualityAndHashCode_Comprehensive()
    {
        var info1 = new PrimitiveInfo("NS", "T1", "string", "uuid", false);
        var info2 = new PrimitiveInfo("NS", "T1", "string", "uuid", false);
        var diffNs = new PrimitiveInfo("OtherNS", "T1", "string", "uuid", false);
        var diffName = new PrimitiveInfo("NS", "T2", "string", "uuid", false);
        var diffType = new PrimitiveInfo("NS", "T1", "number", "uuid", false);
        var diffFmt = new PrimitiveInfo("NS", "T1", "string", "date", false);
        var diffEnum = new PrimitiveInfo("NS", "T1", "string", "uuid", true);

        Assert.True(info1.Equals(info2));
        Assert.True(info1.Equals((object)info2));
        Assert.False(info1.Equals(diffNs));
        Assert.False(info1.Equals(diffName));
        Assert.False(info1.Equals(diffType));
        Assert.False(info1.Equals(diffFmt));
        Assert.False(info1.Equals(diffEnum));
        Assert.False(info1.Equals((object?)null));
        Assert.False(info1.Equals("not an info"));

        info1.GetHashCode().Should().Be(info2.GetHashCode());
        info1.GetHashCode().Should().NotBe(diffNs.GetHashCode());
        info1.GetHashCode().Should().NotBe(diffName.GetHashCode());
        info1.GetHashCode().Should().NotBe(diffType.GetHashCode());
        info1.GetHashCode().Should().NotBe(diffFmt.GetHashCode());
        info1.GetHashCode().Should().NotBe(diffEnum.GetHashCode());
    }

    [Fact]
    public void Generator_WithStrongIdInt32AndInt64_AndNonGenericSmartEnum_GeneratesCorrectTypes()
    {
        string source = @"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.StrongIdAttribute<int>]
public readonly partial struct Int32Id { }

[EricksonLopez.DomainPrimitives.StrongIdAttribute<long>]
public readonly partial struct Int64Id { }

[EricksonLopez.DomainPrimitives.SmartEnumAttribute]
public readonly partial struct NonGenericSmartEnum { }
";
        var compilation = CreateCompilation(source);
        var generator = new OpenApiSchemaFilterGenerator();
        var driver = CSharpGeneratorDriver.Create(new[] { generator.AsSourceGenerator() }, parseOptions: ParseOptions);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));
        generatedSource.Should().Contain("typeof(global::TestNamespace.Int32Id)");
        generatedSource.Should().Contain("typeof(global::TestNamespace.Int64Id)");
        generatedSource.Should().Contain("typeof(global::TestNamespace.NonGenericSmartEnum)");
    }

    [Fact]
    public void Generator_WithUnresolvedAttribute_DoesNotGenerateFilter()
    {
        string source = @"
namespace TestNamespace;
[UnknownUnresolvedAttribute]
public readonly partial struct UnresolvedStruct { }
";
        var syntaxTrees = new[] { CSharpSyntaxTree.ParseText(source, ParseOptions) };
        var compilation = CSharpCompilation.Create("compilation", syntaxTrees, null, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var generator = new OpenApiSchemaFilterGenerator();
        var driver = CSharpGeneratorDriver.Create(new[] { generator.AsSourceGenerator() }, parseOptions: ParseOptions);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        outputCompilation.SyntaxTrees.Count().Should().Be(1);
    }

    [Fact]
    public void Generator_WithAllNumericDateSmartEnumValidationAndNativeTransformer_CoversAllBranches()
    {
        string source = @"
namespace Microsoft.AspNetCore.OpenApi
{
    public interface IOpenApiSchemaTransformer { }
}
namespace Microsoft.OpenApi.Models
{
    public class OpenApiSchema { }
}
namespace EricksonLopez.DomainPrimitives
{
    public class NumericPrimitiveAttribute : System.Attribute { }
    public class DapperAttribute : System.Attribute { }
    public class EFCoreAttribute : System.Attribute { }
    public class DomainPrimitivesDefaultsAttribute : System.Attribute { }
    public class AspNetCoreAttribute : System.Attribute { }
}
namespace EricksonLopez.DomainPrimitives.Validation
{
    public class MinLengthAttribute : System.Attribute { public MinLengthAttribute() {} public MinLengthAttribute(int v) {} }
    public class MaxLengthAttribute : System.Attribute { public MaxLengthAttribute() {} public MaxLengthAttribute(int v) {} }
    public class LengthAttribute : System.Attribute { public LengthAttribute(int a, int b) {} }
    public class ExactLengthAttribute : System.Attribute { public ExactLengthAttribute() {} public ExactLengthAttribute(int v) {} }
    public class RegexAttribute : System.Attribute { public RegexAttribute() {} public RegexAttribute(string p) {} }
    public class PrimitiveRangeAttribute : System.Attribute
    {
        public PrimitiveRangeAttribute() {}
        public PrimitiveRangeAttribute(int a, int b) {}
        public PrimitiveRangeAttribute(double a, double b) {}
        public PrimitiveRangeAttribute(long a, long b) {}
        public PrimitiveRangeAttribute(float a, float b) {}
        public PrimitiveRangeAttribute(object a, object b) {}
        public PrimitiveRangeAttribute(string a, string b) {}
    }
}
namespace CustomNs
{
    public class ValueObjectAttribute : System.Attribute { }
}
namespace TestNamespace
{
    [EricksonLopez.DomainPrimitives.NumericPrimitiveAttribute]
    public readonly partial struct NonGenericNum { }
    [EricksonLopez.DomainPrimitives.NumericPrimitiveAttribute<short>]
    public readonly partial struct ShortNum { }
    [EricksonLopez.DomainPrimitives.NumericPrimitiveAttribute<byte>]
    public readonly partial struct ByteNum { }
    [EricksonLopez.DomainPrimitives.NumericPrimitiveAttribute<sbyte>]
    public readonly partial struct SByteNum { }
    [EricksonLopez.DomainPrimitives.NumericPrimitiveAttribute<ushort>]
    public readonly partial struct UShortNum { }
    [EricksonLopez.DomainPrimitives.NumericPrimitiveAttribute<uint>]
    public readonly partial struct UIntNum { }
    [EricksonLopez.DomainPrimitives.NumericPrimitiveAttribute<long>]
    public readonly partial struct LongNum { }
    [EricksonLopez.DomainPrimitives.NumericPrimitiveAttribute<ulong>]
    public readonly partial struct ULongNum { }
    [EricksonLopez.DomainPrimitives.NumericPrimitiveAttribute<float>]
    public readonly partial struct FloatNum { }
    [EricksonLopez.DomainPrimitives.NumericPrimitiveAttribute<double>]
    public readonly partial struct DoubleNum { }

    [EricksonLopez.DomainPrimitives.DatePrimitive]
    public readonly partial struct DefaultDateOnly { }
    [EricksonLopez.DomainPrimitives.DatePrimitive(Kind = 1)]
    public readonly partial struct DateTimeKind1 { }
    [EricksonLopez.DomainPrimitives.DatePrimitive(Kind = 2)]
    public readonly partial struct DateTimeOffsetKind2 { }
    [EricksonLopez.DomainPrimitives.DatePrimitive(Kind = 3)]
    public readonly partial struct TimeOnlyKind3 { }
    [EricksonLopez.DomainPrimitives.DatePrimitive(Kind = 99)]
    public readonly partial struct FallbackDateKind99 { }

    [EricksonLopez.DomainPrimitives.Age]
    public readonly partial struct AgeShortcut { }
    [EricksonLopez.DomainPrimitives.Latitude]
    public readonly partial struct LatShortcut { }
    [EricksonLopez.DomainPrimitives.TimeRange]
    public readonly partial struct TimeShortcut { }
    [EricksonLopez.DomainPrimitives.Price]
    public readonly partial struct PriceShortcut { }
    [EricksonLopez.DomainPrimitives.Slug]
    public readonly partial struct SlugShortcut { }

    [EricksonLopez.DomainPrimitives.SmartEnumAttribute<short>]
    public readonly partial struct ShortSmartEnum { }
    [EricksonLopez.DomainPrimitives.SmartEnumAttribute<byte>]
    public readonly partial struct ByteSmartEnum { }

    [EricksonLopez.DomainPrimitives.CountryCode]
    public readonly partial struct IsoCountry { }

    [EricksonLopez.DomainPrimitives.StringPrimitive]
    [EricksonLopez.DomainPrimitives.Validation.MinLength(3)]
    public readonly partial struct MinOnlyStr { }

    [EricksonLopez.DomainPrimitives.StringPrimitive]
    [EricksonLopez.DomainPrimitives.Validation.MinLength()]
    [EricksonLopez.DomainPrimitives.Validation.MaxLength()]
    [EricksonLopez.DomainPrimitives.Validation.ExactLength()]
    [EricksonLopez.DomainPrimitives.Validation.Regex()]
    [EricksonLopez.DomainPrimitives.Validation.PrimitiveRange()]
    public readonly partial struct EmptyValAttrStr { }

    [EricksonLopez.DomainPrimitives.StringPrimitive]
    [EricksonLopez.DomainPrimitives.Validation.MinLength(3)]
    [EricksonLopez.DomainPrimitives.Validation.MaxLength(40)]
    [EricksonLopez.DomainPrimitives.Validation.Regex(""^[a-z]+$"")]
    public readonly partial struct MinMaxRegexStr { }

    [EricksonLopez.DomainPrimitives.StringPrimitive]
    [EricksonLopez.DomainPrimitives.Validation.Length(2, 10)]
    public readonly partial struct LengthStr { }

    [EricksonLopez.DomainPrimitives.StringPrimitive]
    [EricksonLopez.DomainPrimitives.Validation.ExactLength(5)]
    public readonly partial struct ExactStr { }

    [EricksonLopez.DomainPrimitives.NumericPrimitiveAttribute<int>]
    [EricksonLopez.DomainPrimitives.Validation.PrimitiveRange(1, 99)]
    public readonly partial struct IntRanged { }

    [EricksonLopez.DomainPrimitives.NumericPrimitiveAttribute<double>]
    [EricksonLopez.DomainPrimitives.Validation.PrimitiveRange(1.5, 9.5)]
    public readonly partial struct DoubleRanged { }

    [EricksonLopez.DomainPrimitives.NumericPrimitiveAttribute<long>]
    [EricksonLopez.DomainPrimitives.Validation.PrimitiveRange(10L, 20L)]
    public readonly partial struct LongRanged { }

    [EricksonLopez.DomainPrimitives.NumericPrimitiveAttribute<float>]
    [EricksonLopez.DomainPrimitives.Validation.PrimitiveRange(1.25f, 2.5f)]
    public readonly partial struct FloatRanged { }

    [EricksonLopez.DomainPrimitives.NumericPrimitiveAttribute<decimal>]
    [EricksonLopez.DomainPrimitives.Validation.PrimitiveRange(""2.5"", ""bad"")]
    public readonly partial struct StringRanged { }

    [EricksonLopez.DomainPrimitives.ValueObject]
    [EricksonLopez.DomainPrimitives.StringPrimitive]
    public readonly partial struct BothVoAndStringIgnored { }

    [CustomNs.ValueObject]
    [EricksonLopez.DomainPrimitives.StringPrimitive]
    public readonly partial struct CustomVoStr { }

    [EricksonLopez.DomainPrimitives.Dapper]
    [EricksonLopez.DomainPrimitives.EFCore]
    [EricksonLopez.DomainPrimitives.DomainPrimitivesDefaults]
    [EricksonLopez.DomainPrimitives.AspNetCore]
    public readonly struct AdapterOnlyStruct { }

    public class Outer
    {
        public class Inner
        {
            [EricksonLopez.DomainPrimitives.Email]
            public readonly partial struct NestedEmail { }
        }
    }
}
";
        var compilation = CreateCompilation(source);
        var generator = new OpenApiSchemaFilterGenerator();
        var driver = CSharpGeneratorDriver.Create(new[] { generator.AsSourceGenerator() }, parseOptions: ParseOptions);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedTrees = outputCompilation.SyntaxTrees.Skip(2).ToList();
        generatedTrees.Should().HaveCount(2);
        var allText = string.Join(Environment.NewLine, generatedTrees.Select(t => t.ToString()));

        static string BlockFor(string text, string typeFqn)
        {
            var marker = $"{{ typeof(global::{typeFqn}), schema =>";
            var idx = text.IndexOf(marker, StringComparison.Ordinal);
            idx.Should().BeGreaterThanOrEqualTo(0, $"missing block for {typeFqn}");
            var end = text.IndexOf("        },", idx, StringComparison.Ordinal);
            return text.Substring(idx, end - idx);
        }

        foreach (var intType in new[] { "TestNamespace.ShortNum", "TestNamespace.ByteNum", "TestNamespace.SByteNum", "TestNamespace.UShortNum", "TestNamespace.UIntNum" })
        {
            var block = BlockFor(allText, intType);
            block.Should().Contain("schema.Type = \"integer\";");
            block.Should().NotContain("schema.Format");
        }

        foreach (var longType in new[] { "TestNamespace.LongNum", "TestNamespace.ULongNum" })
        {
            var block = BlockFor(allText, longType);
            block.Should().Contain("schema.Type = \"integer\";");
            block.Should().Contain("schema.Format = \"int64\";");
        }

        BlockFor(allText, "TestNamespace.FloatNum").Should().Contain("schema.Type = \"number\";").And.Contain("schema.Format = \"float\";");
        BlockFor(allText, "TestNamespace.DoubleNum").Should().Contain("schema.Type = \"number\";").And.Contain("schema.Format = \"double\";");
        BlockFor(allText, "TestNamespace.DefaultDateOnly").Should().Contain("schema.Type = \"string\";").And.Contain("schema.Format = \"date\";");
        BlockFor(allText, "TestNamespace.DateTimeKind1").Should().Contain("schema.Format = \"date-time\";");
        BlockFor(allText, "TestNamespace.DateTimeOffsetKind2").Should().Contain("schema.Format = \"date-time\";");
        BlockFor(allText, "TestNamespace.TimeOnlyKind3").Should().Contain("schema.Format = \"time\";");
        BlockFor(allText, "TestNamespace.FallbackDateKind99").Should().Contain("schema.Format = \"date\";");

        BlockFor(allText, "TestNamespace.AgeShortcut").Should().Contain("schema.Type = \"integer\";");
        BlockFor(allText, "TestNamespace.LatShortcut").Should().Contain("schema.Type = \"number\";").And.Contain("schema.Format = \"double\";");
        BlockFor(allText, "TestNamespace.TimeShortcut").Should().Contain("schema.Type = \"string\";").And.Contain("schema.Format = \"time\";");
        BlockFor(allText, "TestNamespace.PriceShortcut").Should().Contain("schema.Type = \"number\";").And.Contain("schema.Format = \"double\";");
        BlockFor(allText, "TestNamespace.SlugShortcut").Should().Contain("schema.Type = \"string\";").And.NotContain("schema.Format");

        BlockFor(allText, "TestNamespace.ShortSmartEnum").Should().Contain("schema.Type = \"integer\";").And.Contain("new global::Microsoft.OpenApi.Any.OpenApiInteger(");
        BlockFor(allText, "TestNamespace.ByteSmartEnum").Should().Contain("schema.Type = \"integer\";").And.Contain("new global::Microsoft.OpenApi.Any.OpenApiInteger(");

        BlockFor(allText, "TestNamespace.MinOnlyStr").Should().Contain("schema.MinLength = 3;").And.NotContain("schema.MaxLength");
        BlockFor(allText, "TestNamespace.EmptyValAttrStr").Should().NotContain("schema.MinLength").And.NotContain("schema.MaxLength").And.NotContain("schema.Pattern");
        BlockFor(allText, "TestNamespace.MinMaxRegexStr").Should().Contain("schema.MinLength = 3;").And.Contain("schema.MaxLength = 40;").And.Contain("schema.Pattern = \"^[a-z]+$\";");
        BlockFor(allText, "TestNamespace.LengthStr").Should().Contain("schema.MinLength = 2;").And.Contain("schema.MaxLength = 10;");
        BlockFor(allText, "TestNamespace.ExactStr").Should().Contain("schema.MinLength = 5;").And.Contain("schema.MaxLength = 5;");
        BlockFor(allText, "TestNamespace.IsoCountry").Should().Contain("schema.MinLength = 2;").And.Contain("schema.MaxLength = 2;");
        BlockFor(allText, "TestNamespace.IntRanged").Should().Contain("schema.Minimum = 1m;").And.Contain("schema.Maximum = 99m;");
        BlockFor(allText, "TestNamespace.DoubleRanged").Should().Contain("schema.Minimum = 1.5m;").And.Contain("schema.Maximum = 9.5m;");
        BlockFor(allText, "TestNamespace.LongRanged").Should().Contain("schema.Minimum = 10m;").And.Contain("schema.Maximum = 20m;");
        BlockFor(allText, "TestNamespace.FloatRanged").Should().Contain("schema.Minimum = 1.25m;").And.Contain("schema.Maximum = 2.5m;");
        BlockFor(allText, "TestNamespace.StringRanged").Should().Contain("schema.Minimum = 2.5m;").And.NotContain("schema.Maximum");

        allText.Should().Contain("class DomainPrimitivesOpenApiSchemaTransformer : global::Microsoft.AspNetCore.OpenApi.IOpenApiSchemaTransformer");
        allText.Should().Contain("typeof(global::TestNamespace.Outer.Inner.NestedEmail)");
        allText.Should().Contain("typeof(global::TestNamespace.CustomVoStr)");
        allText.Should().NotContain("AdapterOnlyStruct");
        allText.Should().NotContain("BothVoAndStringIgnored");

        // Exact snapshot assertion of generated OpenApiSchemaTransformer to kill all template mutations
        var transformerExact = OpenApiSchemaFilterGenerator.GenerateOpenApiTransformerSource(
            new[] { new PrimitiveInfo("Ns", "DemoPrim", "string", "email", false, false, 3, 254, "^a$", 1.5, 9.5, "") });
        var expectedTransformer = @"// <auto-generated />
#nullable enable

namespace EricksonLopez.DomainPrimitives.OpenApi.Generated;

/// <summary>
/// Transforms OpenAPI schemas for domain primitives using the native <c>Microsoft.AspNetCore.OpenApi</c> pipeline.
/// </summary>
[global::System.CodeDom.Compiler.GeneratedCode(""EricksonLopez.DomainPrimitives.OpenApi.SourceGenerators"", ""4.0.0"")]
[global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public sealed class DomainPrimitivesOpenApiSchemaTransformer : global::Microsoft.AspNetCore.OpenApi.IOpenApiSchemaTransformer
{
    private readonly global::System.Collections.Generic.Dictionary<global::System.Type, global::System.Action<global::Microsoft.OpenApi.Models.OpenApiSchema>> _schemaConfigs = new()
    {
        { typeof(global::Ns.DemoPrim), schema =>
            {
                schema.Type = ""string"";
                schema.Format = ""email"";
                schema.MinLength = 3;
                schema.MaxLength = 254;
                schema.Pattern = ""^a$"";
                schema.Minimum = 1.5m;
                schema.Maximum = 9.5m;
            }
        },
    };

    /// <summary>
    /// Transforms <paramref name=""schema""/> to reflect the domain primitive schema constraints of the target CLR type.
    /// </summary>
    /// <param name=""schema"">The <see cref=""global::Microsoft.OpenApi.Models.OpenApiSchema""/> to configure.</param>
    /// <param name=""context"">The <see cref=""global::Microsoft.AspNetCore.OpenApi.OpenApiSchemaTransformerContext""/> providing JSON type metadata.</param>
    /// <param name=""cancellationToken"">A cancellation token accepted to satisfy the transformer contract; not observed by this synchronous in-memory implementation.</param>
    /// <returns>A completed <see cref=""global::System.Threading.Tasks.Task""/> representing the synchronous schema transformation.</returns>
    public global::System.Threading.Tasks.Task TransformAsync(global::Microsoft.OpenApi.Models.OpenApiSchema schema, global::Microsoft.AspNetCore.OpenApi.OpenApiSchemaTransformerContext context, global::System.Threading.CancellationToken cancellationToken)
    {
        var clrType = context.JsonTypeInfo.Type;
        var targetType = global::System.Nullable.GetUnderlyingType(clrType) ?? clrType;
        if (_schemaConfigs.TryGetValue(targetType, out var configAction))
        {
            schema.Properties?.Clear();
            schema.Required?.Clear();
            configAction(schema);
        }
        return global::System.Threading.Tasks.Task.CompletedTask;
    }
}";
        transformerExact.Replace("\r\n", "\n").Trim().Should().Be(expectedTransformer.Replace("\r\n", "\n").Trim());

        // Partial OpenApi (only IOpenApiSchemaTransformer without OpenApiSchema) must NOT emit transformer
        var partialComp = CreateCompilation("namespace Microsoft.AspNetCore.OpenApi { public interface IOpenApiSchemaTransformer {} } namespace T { [EricksonLopez.DomainPrimitives.Email] public readonly partial struct E {} }");
        driver.RunGeneratorsAndUpdateCompilation(partialComp, out var partialOut, out _);
        partialOut.SyntaxTrees.Skip(2).Should().HaveCount(1);
    }

    [Fact]
    public void Generator_WithReferencedAssemblyAndEquatableSequence_GeneratesAllAndCaches()
    {
        var baseRefs = AppDomain.CurrentDomain.GetAssemblies()
            .Where(a => !a.IsDynamic && !string.IsNullOrWhiteSpace(a.Location))
            .Select(a => MetadataReference.CreateFromFile(a.Location))
            .Cast<MetadataReference>()
            .ToArray();

        string dpSource = "namespace EricksonLopez.DomainPrimitives { public sealed class EmailAttribute : System.Attribute { } }";
        var dpComp = CSharpCompilation.Create("EricksonLopez.DomainPrimitives", new[] { CSharpSyntaxTree.ParseText(dpSource, ParseOptions) }, baseRefs, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using var dpMs = new System.IO.MemoryStream();
        dpComp.Emit(dpMs).Success.Should().BeTrue();
        var dpRef = MetadataReference.CreateFromImage(dpMs.ToArray());

        var absComp = CSharpCompilation.Create("EricksonLopez.DomainPrimitives.Abstractions", new[] { CSharpSyntaxTree.ParseText(dpSource, ParseOptions) }, baseRefs, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using var absMs = new System.IO.MemoryStream();
        absComp.Emit(absMs).Success.Should().BeTrue();
        var absRef = MetadataReference.CreateFromImage(absMs.ToArray());

        string extSource = @"
namespace ExtNs.Sub
{
    [EricksonLopez.DomainPrimitives.Email]
    public readonly partial struct ExtEmail { }
    public class Box { [EricksonLopez.DomainPrimitives.Email] public readonly partial struct NestedExtEmail { } }
    [EricksonLopez.DomainPrimitives.Email]
    internal readonly partial struct InternalExtEmail { }
    public readonly struct PlainExt { }
}";
        var extComp = CSharpCompilation.Create("ExtOpenApiLib", new[] { CSharpSyntaxTree.ParseText(extSource, ParseOptions) }, baseRefs.Concat(new[] { dpRef }), new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using var extMs = new System.IO.MemoryStream();
        extComp.Emit(extMs).Success.Should().BeTrue();
        var extRef = MetadataReference.CreateFromImage(extMs.ToArray());

        var unrelatedComp = CSharpCompilation.Create("UnrelatedLib", new[] { CSharpSyntaxTree.ParseText("namespace U { public struct S {} }", ParseOptions) }, baseRefs, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using var unMs = new System.IO.MemoryStream();
        unrelatedComp.Emit(unMs).Success.Should().BeTrue();
        var unRef = MetadataReference.CreateFromImage(unMs.ToArray());

        string appSource = "namespace AppNs; [EricksonLopez.DomainPrimitives.Email] public readonly partial struct LocalEmail { }";
        var appComp = CSharpCompilation.Create("App", new[] { CSharpSyntaxTree.ParseText(appSource, ParseOptions) }, baseRefs.Concat(new[] { dpRef, extRef, unRef }), new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var driver = CSharpGeneratorDriver.Create(new[] { new OpenApiSchemaFilterGenerator().AsSourceGenerator() }, parseOptions: ParseOptions, driverOptions: new GeneratorDriverOptions(default, trackIncrementalGeneratorSteps: true));
        var run1 = driver.RunGenerators(appComp);
        var genText = string.Join(Environment.NewLine, run1.GetRunResult().GeneratedTrees.Select(t => t.ToString()));

        genText.Should().Contain("typeof(global::ExtNs.Sub.ExtEmail)");
        genText.Should().Contain("typeof(global::ExtNs.Sub.Box.NestedExtEmail)");
        genText.Should().Contain("typeof(global::AppNs.LocalEmail)");
        genText.Should().NotContain("InternalExtEmail");
        genText.Should().NotContain("PlainExt");

        var run2 = run1.RunGenerators(appComp.AddSyntaxTrees(CSharpSyntaxTree.ParseText("namespace AppNs { public class Unused {} }", ParseOptions)));
        run2.GetRunResult().Results.Single().TrackedOutputSteps.Values.SelectMany(s => s).SelectMany(o => o.Outputs)
            .Should().Contain(o => o.Reason == IncrementalStepRunReason.Cached);

        EricksonLopez.DomainPrimitives.Internal.GeneratorAssemblyHelpers.ReferencesDomainPrimitives(dpComp.Assembly).Should().BeTrue();
        EricksonLopez.DomainPrimitives.Internal.GeneratorAssemblyHelpers.ReferencesDomainPrimitives(absComp.Assembly).Should().BeTrue();
        var absConsumer = CSharpCompilation.Create("AbsConsumer", Array.Empty<SyntaxTree>(), baseRefs.Concat(new[] { absRef }), new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        EricksonLopez.DomainPrimitives.Internal.GeneratorAssemblyHelpers.ReferencesDomainPrimitives(absConsumer.Assembly).Should().BeTrue();
        EricksonLopez.DomainPrimitives.Internal.GeneratorAssemblyHelpers.ReferencesDomainPrimitives(unrelatedComp.Assembly).Should().BeFalse();

        var p1 = new PrimitiveInfo("Ns", "A", "string", "", false, false, null, null, null, null, null, "");
        var p2 = new PrimitiveInfo("Ns", "B", "string", "", false, false, null, null, null, null, null, "");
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
        seq1.Equals(new EricksonLopez.DomainPrimitives.Internal.EquatableSequence<PrimitiveInfo>(System.Collections.Immutable.ImmutableArray.Create(p1, new PrimitiveInfo("Ns", "C", "string", "", false, false, null, null, null, null, null, "")))).Should().BeFalse();
        seq1.GetHashCode().Should().Be(unchecked((((17 * 31) + p1.GetHashCode()) * 31) + p2.GetHashCode()));
        var list = new List<PrimitiveInfo>();
        foreach (var item in (System.Collections.IEnumerable)seq1) list.Add((PrimitiveInfo)item);
        list.Should().Equal(p1, p2);
    }
}





