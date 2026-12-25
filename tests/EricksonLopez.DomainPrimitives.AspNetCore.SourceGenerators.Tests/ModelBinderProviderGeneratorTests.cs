// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Linq;
using AwesomeAssertions;
using EricksonLopez.DomainPrimitives.AspNetCore.SourceGenerators;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace EricksonLopez.DomainPrimitives.AspNetCore.SourceGenerators.Tests;

public class ModelBinderProviderGeneratorTests
{
    private static Compilation CreateCompilation(string source)
    {
        string dummyAttributes = @"
namespace EricksonLopez.DomainPrimitives
{
    public class AspNetCoreAttribute : System.Attribute { }
    public class StringPrimitiveAttribute : System.Attribute { }
    public class StrongIdAttribute<T> : System.Attribute { }
    public class ValueObjectAttribute : System.Attribute { }
    public class EmailAttribute : System.Attribute { }
}
namespace System
{
    public struct Guid {}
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
    public void Generator_WithAspNetCoreAttributeAndStringPrimitive_ShouldGenerateModelBinder()
    {
        string source = @"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.AspNetCoreAttribute]
[EricksonLopez.DomainPrimitives.StringPrimitiveAttribute]
public readonly partial struct NameId { }
";
        var compilation = CreateCompilation(source);
        var generator = new ModelBinderProviderGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));
        generatedSource.Should().Contain("new global::EricksonLopez.DomainPrimitives.AspNetCore.DomainPrimitiveModelBinder<global::TestNamespace.NameId>()");
        generatedSource.Should().Contain("class GeneratedDomainPrimitiveModelBinderProvider : global::Microsoft.AspNetCore.Mvc.ModelBinding.IModelBinderProvider");
        generatedSource.Should().Contain("if (_binders.TryGetValue(context.Metadata.UnderlyingOrModelType, out var binder))");
    }

    [Fact]
    public void Generator_WithStrongId_ShouldGenerateModelBinder()
    {
        string source = @"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.AspNetCoreAttribute]
[EricksonLopez.DomainPrimitives.StrongIdAttribute<Guid>]
public readonly partial struct UserGuid { }
";
        var compilation = CreateCompilation(source);
        var generator = new ModelBinderProviderGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));
        generatedSource.Should().Contain("new global::EricksonLopez.DomainPrimitives.AspNetCore.DomainPrimitiveModelBinder<global::TestNamespace.UserGuid>()");
    }

    [Fact]
    public void Generator_WithValueObject_ShouldGenerateModelBinder()
    {
        string source = @"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.AspNetCoreAttribute]
[EricksonLopez.DomainPrimitives.ValueObjectAttribute]
public readonly partial struct Address { }
";
        var compilation = CreateCompilation(source);
        var generator = new ModelBinderProviderGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));
        generatedSource.Should().Contain("new global::EricksonLopez.DomainPrimitives.AspNetCore.DomainPrimitiveModelBinder<global::TestNamespace.Address>()");
    }

    [Fact]
    public void Generator_WithShortcutAttribute_ShouldGenerateModelBinder()
    {
        string source = @"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.AspNetCoreAttribute]
[EricksonLopez.DomainPrimitives.EmailAttribute]
public readonly partial struct UserEmail { }
";
        var compilation = CreateCompilation(source);
        var generator = new ModelBinderProviderGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));
        generatedSource.Should().Contain("new global::EricksonLopez.DomainPrimitives.AspNetCore.DomainPrimitiveModelBinder<global::TestNamespace.UserEmail>()");
    }

    [Fact]
    public void Generator_WithGlobalNamespaceStruct_GeneratesModelBinderWithoutNamespace()
    {
        string source = @"
[EricksonLopez.DomainPrimitives.StringPrimitiveAttribute]
public readonly partial struct GlobalId { }
";
        var compilation = CreateCompilation(source);
        var generator = new ModelBinderProviderGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));
        generatedSource.Should().Contain("{ typeof(global::GlobalId), new global::EricksonLopez.DomainPrimitives.AspNetCore.DomainPrimitiveModelBinder<global::GlobalId>() },");
        generatedSource.Should().Contain("options.ModelBinderProviders.Insert(0, new GeneratedDomainPrimitiveModelBinderProvider());");
    }

    [Fact]
    public void Generator_WithRecordStruct_ShouldGenerateModelBinder()
    {
        string source = @"
namespace EricksonLopez.DomainPrimitives
{
    public class NumericPrimitiveAttribute : System.Attribute { }
}
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.NumericPrimitiveAttribute]
public readonly partial record struct ItemScore { }
";
        var compilation = CreateCompilation(source);
        var generator = new ModelBinderProviderGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));
        generatedSource.Should().Contain("new global::EricksonLopez.DomainPrimitives.AspNetCore.DomainPrimitiveModelBinder<global::TestNamespace.ItemScore>()");
    }

    [Fact]
    public void Generator_WithCodeAttribute_ShouldGenerateModelBinder()
    {
        string source = @"
namespace EricksonLopez.DomainPrimitives
{
    public class CountryCodeAttribute : System.Attribute { }
}
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.CountryCodeAttribute]
public readonly partial record struct CountryCode { }
";
        var compilation = CreateCompilation(source);
        var generator = new ModelBinderProviderGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(2).Select(t => t.ToString()));
        generatedSource.Should().Contain("new global::EricksonLopez.DomainPrimitives.AspNetCore.DomainPrimitiveModelBinder<global::TestNamespace.CountryCode>()");
    }

    [Fact]
    public void Generator_WithClass_ShouldNotGenerateModelBinder()
    {
        string source = @"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.StringPrimitiveAttribute]
public class NotAStruct { }
";
        var compilation = CreateCompilation(source);
        var generator = new ModelBinderProviderGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        outputCompilation.SyntaxTrees.Count().Should().Be(2);
    }

    [Fact]
    public void Generator_WithRecordClass_ShouldNotGenerateModelBinder()
    {
        string source = @"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.StringPrimitiveAttribute]
public record NotAStructRecord { }
";
        var compilation = CreateCompilation(source);
        var generator = new ModelBinderProviderGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        outputCompilation.SyntaxTrees.Count().Should().Be(2);
    }

    [Fact]
    public void Generator_WithoutPrimitives_ShouldNotGenerateSource()
    {
        string source = @"
namespace TestNamespace;
public struct PlainStruct { }
";
        var compilation = CreateCompilation(source);
        var generator = new ModelBinderProviderGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        outputCompilation.SyntaxTrees.Count().Should().Be(2);
    }

    [Fact]
    public void Generator_WithDuplicatePrimitives_GeneratesDistinctEntries()
    {
        string source = @"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.StringPrimitiveAttribute]
public readonly partial record struct DupId { }
";
        var syntaxTrees = new[] {
            CSharpSyntaxTree.ParseText(source),
            CSharpSyntaxTree.ParseText(source),
            CSharpSyntaxTree.ParseText(@"
namespace EricksonLopez.DomainPrimitives
{
    public class StringPrimitiveAttribute : System.Attribute { }
}")
        };
        var references = AppDomain.CurrentDomain.GetAssemblies()
            .Where(a => !a.IsDynamic && !string.IsNullOrWhiteSpace(a.Location))
            .Select(a => MetadataReference.CreateFromFile(a.Location))
            .Cast<MetadataReference>()
            .ToArray();

        var compilation = CSharpCompilation.Create("compilation", syntaxTrees, references, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var generator = new ModelBinderProviderGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var generatedSource = string.Join(Environment.NewLine, outputCompilation.SyntaxTrees.Skip(3).Select(t => t.ToString()));
        int count = generatedSource.Split(new[] { "new global::EricksonLopez.DomainPrimitives.AspNetCore.DomainPrimitiveModelBinder<global::TestNamespace.DupId>()" }, StringSplitOptions.None).Length - 1;
        count.Should().Be(1);
    }

    [Fact]
    public void GenerateSourceCode_WithPrimitives_ProducesExactExpectedOutput()
    {
        var code = ModelBinderProviderGenerator.GenerateSourceCode(new[] { new PrimitiveInfo("TestNs", "MyPrim") });
        var expected = @"// <auto-generated />
#nullable enable

namespace EricksonLopez.DomainPrimitives.AspNetCore.Generated;

/// <summary>
/// Provides a source-generated <see cref=""global::Microsoft.AspNetCore.Mvc.ModelBinding.IModelBinderProvider""/> that maps domain primitives without reflection.
/// </summary>
[global::System.CodeDom.Compiler.GeneratedCode(""EricksonLopez.DomainPrimitives.AspNetCore.SourceGenerators"", ""4.0.0"")]
[global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public sealed class GeneratedDomainPrimitiveModelBinderProvider : global::Microsoft.AspNetCore.Mvc.ModelBinding.IModelBinderProvider
{
    private readonly global::System.Collections.Generic.Dictionary<global::System.Type, global::Microsoft.AspNetCore.Mvc.ModelBinding.IModelBinder> _binders = new()
    {
        { typeof(global::TestNs.MyPrim), new global::EricksonLopez.DomainPrimitives.AspNetCore.DomainPrimitiveModelBinder<global::TestNs.MyPrim>() },
    };

    /// <summary>
    /// Returns the source-generated <see cref=""global::Microsoft.AspNetCore.Mvc.ModelBinding.IModelBinder""/> for the target domain primitive type, if registered.
    /// </summary>
    /// <param name=""context"">The <see cref=""global::Microsoft.AspNetCore.Mvc.ModelBinding.ModelBinderProviderContext""/> describing the model to bind.</param>
    /// <returns>The matching <see cref=""global::Microsoft.AspNetCore.Mvc.ModelBinding.IModelBinder""/> instance, or <see langword=""null""/> when the model type is not a generated domain primitive.</returns>
    /// <exception cref=""global::System.ArgumentNullException""><paramref name=""context""/> is <see langword=""null""/>.</exception>
    public global::Microsoft.AspNetCore.Mvc.ModelBinding.IModelBinder? GetBinder(global::Microsoft.AspNetCore.Mvc.ModelBinding.ModelBinderProviderContext context)
    {
        global::System.ArgumentNullException.ThrowIfNull(context);
        if (_binders.TryGetValue(context.Metadata.UnderlyingOrModelType, out var binder))
        {
            return binder;
        }
        return null;
    }
}

/// <summary>
/// Provides extension methods for registering source-generated domain primitive model binders.
/// </summary>
[global::System.CodeDom.Compiler.GeneratedCode(""EricksonLopez.DomainPrimitives.AspNetCore.SourceGenerators"", ""4.0.0"")]
[global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public static class GeneratedDomainPrimitivesServiceCollectionExtensions
{
    /// <summary>
    /// Registers the source-generated domain primitive model binder provider and fallback MVC conventions.
    /// </summary>
    /// <param name=""services"">The <see cref=""global::Microsoft.Extensions.DependencyInjection.IServiceCollection""/> to configure.</param>
    /// <returns>The same <paramref name=""services""/> instance for fluent chaining.</returns>
    public static global::Microsoft.Extensions.DependencyInjection.IServiceCollection AddGeneratedDomainPrimitivesModelBinding(this global::Microsoft.Extensions.DependencyInjection.IServiceCollection services)
    {
        global::Microsoft.Extensions.DependencyInjection.OptionsServiceCollectionExtensions.Configure<global::Microsoft.AspNetCore.Mvc.MvcOptions>(services, options =>
        {
            global::EricksonLopez.DomainPrimitives.AspNetCore.DomainPrimitivesMvcBuilderExtensions.AddDomainPrimitivesModelBinding(options);
            options.ModelBinderProviders.Insert(0, new GeneratedDomainPrimitiveModelBinderProvider());
        });
        return services;
    }
}
";
        code.Replace("\r\n", "\n").Trim().Should().Be(expected.Replace("\r\n", "\n").Trim());
    }

    [Fact]
    public void Generator_WithOnlyAspNetCoreAttribute_DoesNotGenerateModelBinder()
    {
        string source = @"
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.AspNetCoreAttribute]
public readonly partial struct OnlyAspNetCore { }
";
        var compilation = CreateCompilation(source);
        var generator = new ModelBinderProviderGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        outputCompilation.SyntaxTrees.Count().Should().Be(2);
    }

    [Fact]
    public void Generator_WithOnlyDomainPrimitivesDefaultsAttribute_DoesNotGenerateModelBinder()
    {
        string source = @"
namespace EricksonLopez.DomainPrimitives
{
    public class DomainPrimitivesDefaultsAttribute : System.Attribute { }
}
namespace TestNamespace;
[EricksonLopez.DomainPrimitives.DomainPrimitivesDefaultsAttribute]
public readonly partial struct OnlyDefaults { }
";
        var compilation = CreateCompilation(source);
        var generator = new ModelBinderProviderGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        outputCompilation.SyntaxTrees.Count().Should().Be(2);
    }

    [Fact]
    public void Generator_WithAttributeInDifferentNamespace_DoesNotGenerateModelBinder()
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
        var generator = new ModelBinderProviderGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        outputCompilation.SyntaxTrees.Count().Should().Be(2);
    }

    [Fact]
    public void ModelBinderProviderGenerator_IsDomainPrimitiveAttribute_ValidatesAttributesCorrectly()
    {
        string source = @"
namespace EricksonLopez.DomainPrimitives
{
    public class AspNetCoreAttribute : System.Attribute { }
    public class DomainPrimitivesDefaultsAttribute : System.Attribute { }
    public class StringPrimitiveAttribute : System.Attribute { }
}
namespace CustomNamespace
{
    public class StringPrimitiveAttribute : System.Attribute { }
}

[EricksonLopez.DomainPrimitives.StringPrimitive]
[EricksonLopez.DomainPrimitives.AspNetCore]
[EricksonLopez.DomainPrimitives.DomainPrimitivesDefaults]
[CustomNamespace.StringPrimitive]
[System.Serializable]
public struct TestAttributesType { }
";
        var compilation = CreateCompilation(source);
        var typeSymbol = compilation.GetTypeByMetadataName("TestAttributesType")!;
        var attrs = typeSymbol.GetAttributes();

        var stringPrimAttr = attrs.First(a => a.AttributeClass?.Name == "StringPrimitiveAttribute" && a.AttributeClass.ContainingNamespace.Name == "DomainPrimitives");
        var aspNetCoreAttr = attrs.First(a => a.AttributeClass?.Name == "AspNetCoreAttribute");
        var defaultsAttr = attrs.First(a => a.AttributeClass?.Name == "DomainPrimitivesDefaultsAttribute");
        var customAttr = attrs.First(a => a.AttributeClass?.ContainingNamespace.Name == "CustomNamespace");
        var serializableAttr = attrs.First(a => a.AttributeClass?.Name == "SerializableAttribute");

        ModelBinderProviderGenerator.IsDomainPrimitiveAttribute(stringPrimAttr).Should().BeTrue();
        ModelBinderProviderGenerator.IsDomainPrimitiveAttribute(aspNetCoreAttr).Should().BeFalse();
        ModelBinderProviderGenerator.IsDomainPrimitiveAttribute(defaultsAttr).Should().BeFalse();
        ModelBinderProviderGenerator.IsDomainPrimitiveAttribute(customAttr).Should().BeFalse();
        ModelBinderProviderGenerator.IsDomainPrimitiveAttribute(serializableAttr).Should().BeFalse();
    }

    [Fact]
    public void Generator_WithUnresolvedAttribute_DoesNotGenerateModelBinder()
    {
        string source = @"
namespace TestNamespace;
[UnresolvedUnknownAttribute]
public readonly partial struct UnresolvedStruct { }
";
        var syntaxTrees = new[] { CSharpSyntaxTree.ParseText(source) };
        var compilation = CSharpCompilation.Create("compilation", syntaxTrees, null, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var typeSymbol = compilation.GetTypeByMetadataName("TestNamespace.UnresolvedStruct")!;
        var unresolvedAttr = typeSymbol.GetAttributes().First();

        ModelBinderProviderGenerator.IsDomainPrimitiveAttribute(unresolvedAttr).Should().BeFalse();

        var generator = new ModelBinderProviderGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        outputCompilation.SyntaxTrees.Count().Should().Be(1);
    }

    [Fact]
    public void Generator_WithReferencedAssemblyAndNestedAndInterfacePrimitives_GeneratesAllAndCaches()
    {
        var baseReferences = AppDomain.CurrentDomain.GetAssemblies()
            .Where(a => !a.IsDynamic && !string.IsNullOrWhiteSpace(a.Location))
            .Select(a => MetadataReference.CreateFromFile(a.Location))
            .Cast<MetadataReference>()
            .ToArray();

        // Build an assembly named "EricksonLopez.DomainPrimitives" so ReferencesDomainPrimitives recognizes references to it
        string dpSource = @"
namespace EricksonLopez.DomainPrimitives
{
    public interface IDomainPrimitive<TSelf, TValue> { }
    public interface INonPrimitiveInDpNs { }
    public sealed class EmailAttribute : System.Attribute { }
    public sealed class EFCoreAttribute : System.Attribute { }
    public sealed class DapperAttribute : System.Attribute { }
    public sealed class OpenApiAttribute : System.Attribute { }
    public sealed class AspNetCoreAttribute : System.Attribute { }
    public sealed class DomainPrimitivesDefaultsAttribute : System.Attribute { }
}";
        var dpComp = CSharpCompilation.Create(
            "EricksonLopez.DomainPrimitives",
            new[] { CSharpSyntaxTree.ParseText(dpSource) },
            baseReferences,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using var dpStream = new System.IO.MemoryStream();
        dpComp.Emit(dpStream).Success.Should().BeTrue();
        var dpRef = MetadataReference.CreateFromImage(dpStream.ToArray());

        // Build a referenced domain assembly containing public, nested, internal, and non-primitive types
        string domainLibSource = @"
namespace ExternalDomain.SubNs
{
    [EricksonLopez.DomainPrimitives.Email]
    public readonly partial struct ExternalEmail { }

    public class ExternalContainer
    {
        [EricksonLopez.DomainPrimitives.Email]
        public readonly partial struct NestedExternalId { }
    }

    [EricksonLopez.DomainPrimitives.Email]
    internal readonly partial struct InternalHiddenEmail { }

    public readonly struct PlainExternalStruct { }
}";
        var domainComp = CSharpCompilation.Create(
            "ExternalDomainAssembly",
            new[] { CSharpSyntaxTree.ParseText(domainLibSource) },
            baseReferences.Concat(new[] { dpRef }),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using var domainStream = new System.IO.MemoryStream();
        domainComp.Emit(domainStream).Success.Should().BeTrue();
        var domainRef = MetadataReference.CreateFromImage(domainStream.ToArray());

        // Build an unrelated referenced assembly (no dependency on EricksonLopez.DomainPrimitives)
        var unrelatedComp = CSharpCompilation.Create(
            "UnrelatedAssembly",
            new[] { CSharpSyntaxTree.ParseText("namespace Unrelated { public struct IgnoredStruct { } }") },
            baseReferences,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using var unrelatedStream = new System.IO.MemoryStream();
        unrelatedComp.Emit(unrelatedStream).Success.Should().BeTrue();
        var unrelatedRef = MetadataReference.CreateFromImage(unrelatedStream.ToArray());

        string appSource = @"
namespace LocalApp;
public class Outer
{
    public class Inner
    {
        [EricksonLopez.DomainPrimitives.Email]
        public readonly partial struct LocalNestedEmail { }
    }
}
public readonly struct ManualInterfacePrimitive : EricksonLopez.DomainPrimitives.IDomainPrimitive<ManualInterfacePrimitive, string> { }
public readonly struct NonPrimitiveDpInterfaceStruct : EricksonLopez.DomainPrimitives.INonPrimitiveInDpNs { }

[EricksonLopez.DomainPrimitives.EFCore]
[EricksonLopez.DomainPrimitives.Dapper]
[EricksonLopez.DomainPrimitives.OpenApi]
[EricksonLopez.DomainPrimitives.AspNetCore]
[EricksonLopez.DomainPrimitives.DomainPrimitivesDefaults]
public readonly struct AdapterAttrsOnlyStruct { }
";
        var appComp = CSharpCompilation.Create(
            "LocalApp",
            new[] { CSharpSyntaxTree.ParseText(appSource) },
            baseReferences.Concat(new[] { dpRef, domainRef, unrelatedRef }),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var generator = new ModelBinderProviderGenerator();
        var driver = CSharpGeneratorDriver.Create(
            new[] { generator.AsSourceGenerator() },
            driverOptions: new GeneratorDriverOptions(default, trackIncrementalGeneratorSteps: true));
        var run1 = driver.RunGenerators(appComp);
        var generated = string.Join(Environment.NewLine, run1.GetRunResult().GeneratedTrees.Select(t => t.ToString()));

        generated.Should().Contain("typeof(global::ExternalDomain.SubNs.ExternalEmail)");
        generated.Should().Contain("typeof(global::ExternalDomain.SubNs.ExternalContainer.NestedExternalId)");
        generated.Should().Contain("typeof(global::LocalApp.Outer.Inner.LocalNestedEmail)");
        generated.Should().Contain("typeof(global::LocalApp.ManualInterfacePrimitive)");
        generated.Should().NotContain("NonPrimitiveDpInterfaceStruct");
        generated.Should().NotContain("InternalHiddenEmail");
        generated.Should().NotContain("PlainExternalStruct");
        generated.Should().NotContain("AdapterAttrsOnlyStruct");
        generated.Should().NotContain("IgnoredStruct");

        // Incremental step caching on unrelated edit
        var updatedComp = appComp.AddSyntaxTrees(CSharpSyntaxTree.ParseText("namespace LocalApp { public class ExtraClass { } }"));
        var run2 = run1.RunGenerators(updatedComp);
        var run2Output = run2.GetRunResult().Results.Single().TrackedOutputSteps;
        run2Output.Values.SelectMany(s => s).SelectMany(o => o.Outputs).Should().Contain(o => o.Reason == IncrementalStepRunReason.Cached);
    }

    [Fact]
    public void EquatableSequence_EqualityAndEnumeration_BehaveAsExpected()
    {
        var emptyDefault = new EricksonLopez.DomainPrimitives.Internal.EquatableSequence<PrimitiveInfo>(default);
        emptyDefault.IsEmpty.Should().BeTrue();
        emptyDefault.Count.Should().Be(0);
        emptyDefault.Values.IsEmpty.Should().BeTrue();
        default(EricksonLopez.DomainPrimitives.Internal.EquatableSequence<PrimitiveInfo>).Values.IsEmpty.Should().BeTrue();

        var p1 = new PrimitiveInfo("Ns", "TypeA");
        var p2 = new PrimitiveInfo("Ns", "TypeB");
        var p3 = new PrimitiveInfo("Ns", "TypeC");

        var seqA1 = new EricksonLopez.DomainPrimitives.Internal.EquatableSequence<PrimitiveInfo>(System.Collections.Immutable.ImmutableArray.Create(p1, p2));
        var seqA2 = new EricksonLopez.DomainPrimitives.Internal.EquatableSequence<PrimitiveInfo>(System.Collections.Immutable.ImmutableArray.Create(p1, p2));
        var seqDiffLen = new EricksonLopez.DomainPrimitives.Internal.EquatableSequence<PrimitiveInfo>(System.Collections.Immutable.ImmutableArray.Create(p1));
        var seqDiffElem = new EricksonLopez.DomainPrimitives.Internal.EquatableSequence<PrimitiveInfo>(System.Collections.Immutable.ImmutableArray.Create(p1, p3));

        seqA1.Count.Should().Be(2);
        seqA1[0].Should().Be(p1);
        seqA1[1].Should().Be(p2);
        seqA1.Equals(seqA2).Should().BeTrue();
        seqA1.Equals((object)seqA2).Should().BeTrue();
        seqA1.Equals((object)seqDiffElem).Should().BeFalse();
        seqA1.Equals("not-a-seq").Should().BeFalse();
        seqA1.Equals(seqDiffLen).Should().BeFalse();
        seqA1.Equals(seqDiffElem).Should().BeFalse();
        int expectedHash = unchecked((((17 * 31) + p1.GetHashCode()) * 31) + p2.GetHashCode());
        seqA1.GetHashCode().Should().Be(expectedHash);
        seqA1.GetHashCode().Should().Be(seqA2.GetHashCode());
        seqA1.GetHashCode().Should().NotBe(seqDiffElem.GetHashCode());

        var enumerated = new List<PrimitiveInfo>();
        foreach (var item in (System.Collections.IEnumerable)seqA1)
        {
            enumerated.Add((PrimitiveInfo)item);
        }
        enumerated.Should().Equal(p1, p2);
    }

    [Fact]
    public void GeneratorAssemblyHelpers_ReferencesDomainPrimitives_ChecksDirectAndTransitiveReferences()
    {
        var baseRefs = AppDomain.CurrentDomain.GetAssemblies()
            .Where(a => !a.IsDynamic && !string.IsNullOrWhiteSpace(a.Location))
            .Select(a => MetadataReference.CreateFromFile(a.Location))
            .Cast<MetadataReference>()
            .ToArray();

        var dpComp = CSharpCompilation.Create("EricksonLopez.DomainPrimitives", Array.Empty<SyntaxTree>(), baseRefs, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using var dpMs = new System.IO.MemoryStream();
        dpComp.Emit(dpMs).Success.Should().BeTrue();
        var dpRef = MetadataReference.CreateFromImage(dpMs.ToArray());

        var absComp = CSharpCompilation.Create("EricksonLopez.DomainPrimitives.Abstractions", Array.Empty<SyntaxTree>(), baseRefs, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using var absMs = new System.IO.MemoryStream();
        absComp.Emit(absMs).Success.Should().BeTrue();
        var absRef = MetadataReference.CreateFromImage(absMs.ToArray());

        var refDpComp = CSharpCompilation.Create("ConsumerDp", Array.Empty<SyntaxTree>(), baseRefs.Concat(new[] { dpRef }), new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var refAbsComp = CSharpCompilation.Create("ConsumerAbs", Array.Empty<SyntaxTree>(), baseRefs.Concat(new[] { absRef }), new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var unrelatedComp = CSharpCompilation.Create("Unrelated", Array.Empty<SyntaxTree>(), baseRefs, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        EricksonLopez.DomainPrimitives.Internal.GeneratorAssemblyHelpers.ReferencesDomainPrimitives(dpComp.Assembly).Should().BeTrue();
        EricksonLopez.DomainPrimitives.Internal.GeneratorAssemblyHelpers.ReferencesDomainPrimitives(absComp.Assembly).Should().BeTrue();
        EricksonLopez.DomainPrimitives.Internal.GeneratorAssemblyHelpers.ReferencesDomainPrimitives(refDpComp.Assembly).Should().BeTrue();
        EricksonLopez.DomainPrimitives.Internal.GeneratorAssemblyHelpers.ReferencesDomainPrimitives(refAbsComp.Assembly).Should().BeTrue();
        EricksonLopez.DomainPrimitives.Internal.GeneratorAssemblyHelpers.ReferencesDomainPrimitives(unrelatedComp.Assembly).Should().BeFalse();
    }
}




