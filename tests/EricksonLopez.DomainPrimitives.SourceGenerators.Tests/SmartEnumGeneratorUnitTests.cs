// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using AwesomeAssertions;
using EricksonLopez.DomainPrimitives.Generators.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace EricksonLopez.DomainPrimitives.Generators.Tests;

public class SmartEnumGeneratorUnitTests
{
    private static SemanticModel CreateSemanticModel(string source)
    {
        var syntaxTree = CSharpSyntaxTree.ParseText(EricksonLopez.DomainPrimitives.SourceGenerators.Tests.TestCompilationHelper.EnsureUsings(source), new CSharpParseOptions(LanguageVersion.CSharp11));
        var compilation = CSharpCompilation.Create(
            "TestAssembly",
            new[] { syntaxTree },
            Basic.Reference.Assemblies.Net80.References.All,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        return compilation.GetSemanticModel(syntaxTree);
    }

    [Fact]
    public void ExtractTypeInfo_NullWhenNotSmartEnum_BehavesAsExpected()
    {
        var source = @"
using System;

namespace TestNamespace
{
    public record struct PlainStruct;

    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public record struct IgnoredStruct;
}";
        var model = CreateSemanticModel(source);
        var records = model.SyntaxTree.GetRoot().DescendantNodes().OfType<RecordDeclarationSyntax>().ToList();
        var plain = SmartEnumGenerator.ExtractTypeInfo(model, records.First(r => r.Identifier.Text == "PlainStruct"), CancellationToken.None);
        plain.Should().BeNull();

        var obs = SmartEnumGenerator.ExtractTypeInfo(model, records.First(r => r.Identifier.Text == "IgnoredStruct"), CancellationToken.None);
        obs.Should().BeNull();
    }

    [Fact]
    public void ExtractTypeInfo_MultiAttribute_FirstGenericSmartEnumMatchesAndBreaks()
    {
        var source = @"
namespace TestNamespace
{
    [EricksonLopez.DomainPrimitives.SmartEnum<int>]
    [NonGenericAttr.SmartEnum]
    public readonly partial record struct MultiAttrEnum;

    public class SmartEnumAttribute : System.Attribute {}
}

namespace EricksonLopez.DomainPrimitives
{
    public class SmartEnumAttribute<T> : System.Attribute {}
}

namespace NonGenericAttr
{
    public class SmartEnumAttribute : System.Attribute {}
}";
        var model = CreateSemanticModel(source);
        var syntax = model.SyntaxTree.GetRoot().DescendantNodes().OfType<RecordDeclarationSyntax>().First();
        var info = SmartEnumGenerator.ExtractTypeInfo(model, syntax, CancellationToken.None);
        info.Should().NotBeNull();
        info!.TypeName.Should().Be("MultiAttrEnum");
        info.BackingTypeName.Should().Be("int");
    }

    [Fact]
    public void ExtractTypeInfo_AttributeWithoutAttributeSuffix_Matches()
    {
        var source = @"
namespace TestNamespace
{
    [CustomNs.SmartEnum<string>]
    public readonly partial record struct SuffixlessEnum;
}

namespace CustomNs
{
    public class SmartEnum<T> : System.Attribute {}
}";
        var model = CreateSemanticModel(source);
        var syntax = model.SyntaxTree.GetRoot().DescendantNodes().OfType<RecordDeclarationSyntax>().First();
        var info = SmartEnumGenerator.ExtractTypeInfo(model, syntax, CancellationToken.None);
        info.Should().NotBeNull();
        info!.TypeName.Should().Be("SuffixlessEnum");
        info.BackingTypeName.Should().Be("string");
    }

    [Fact]
    public void ExtractTypeInfo_CancellationRequested_Throws()
    {
        var source = @"
namespace TestNamespace
{
    public record struct PlainStruct;
}";
        var model = CreateSemanticModel(source);
        var syntax = model.SyntaxTree.GetRoot().DescendantNodes().OfType<RecordDeclarationSyntax>().First();
        var cts = new CancellationTokenSource();
        cts.Cancel();

        var act = () => SmartEnumGenerator.ExtractTypeInfo(model, syntax, cts.Token);
        act.Should().Throw<OperationCanceledException>();
    }

    [Fact]
    public void ExtractTypeInfo_ValueTypeAndRefTypeAndGlobalNamespace_Extracted()
    {
        var source = @"
using EricksonLopez.DomainPrimitives;

[assembly: DomainPrimitivesDefaults(ExceptionType = typeof(System.InvalidOperationException))]

[SmartEnum<int>]
public readonly partial record struct GlobalEnum
{
    public static readonly GlobalEnum First = new(1, nameof(First));
    public static GlobalEnum Second { get; } = new(2, nameof(Second));
    public static readonly int OtherField = 10;
    public static string OtherProp => ""test"";
    public readonly int InstanceField = 5;
}

namespace TestNamespace
{
    [SmartEnum<string>]
    public readonly partial record struct StringSmartEnum
    {
        public static readonly StringSmartEnum Active = new(""ACT"", nameof(Active));
        public static readonly StringSmartEnum Inactive = new(""INA"", nameof(Inactive));
    }
}

namespace EricksonLopez.DomainPrimitives
{
    public class DomainPrimitivesDefaultsAttribute : System.Attribute { public System.Type ExceptionType { get; set; } }
    public class SmartEnumAttribute<T> : System.Attribute {}
}";
        var model = CreateSemanticModel(source);
        var records = model.SyntaxTree.GetRoot().DescendantNodes().OfType<RecordDeclarationSyntax>().ToList();

        var globalEnum = SmartEnumGenerator.ExtractTypeInfo(model, records.First(r => r.Identifier.Text == "GlobalEnum"), CancellationToken.None);
        globalEnum.Should().NotBeNull();
        globalEnum!.Namespace.Should().BeEmpty();
        globalEnum.TypeName.Should().Be("GlobalEnum");
        globalEnum.BackingTypeName.Should().Be("int");
        globalEnum.IsReferenceType.Should().BeFalse();
        globalEnum.MemberNames.Values.Should().Equal("First", "Second");
        globalEnum.CustomExceptionType.Should().Be("global::System.InvalidOperationException");

        var strEnum = SmartEnumGenerator.ExtractTypeInfo(model, records.First(r => r.Identifier.Text == "StringSmartEnum"), CancellationToken.None);
        strEnum.Should().NotBeNull();
        strEnum!.Namespace.Should().Be("TestNamespace");
        strEnum.TypeName.Should().Be("StringSmartEnum");
        strEnum.BackingTypeName.Should().Be("string");
        strEnum.IsReferenceType.Should().BeTrue();
        strEnum.MemberNames.Values.Should().Equal("Active", "Inactive");
    }

    [Fact]
    public void ExtractTypeInfo_NonGenericSmartEnumAttribute_ReturnsNull()
    {
        var source = @"
namespace TestNamespace
{
    [SmartEnum]
    public record struct NonGenericSmartEnum;

    public class SmartEnumAttribute : System.Attribute {}
}";
        var model = CreateSemanticModel(source);
        var syntax = model.SyntaxTree.GetRoot().DescendantNodes().OfType<RecordDeclarationSyntax>().First();
        var info = SmartEnumGenerator.ExtractTypeInfo(model, syntax, CancellationToken.None);
        info.Should().BeNull();
    }

    [Fact]
    public void GenerateSmartEnum_WithValueTypeAndMembers_Generated()
    {
        var info = new SmartEnumTypeInfo(
            Namespace: "TestNamespace",
            TypeName: "StatusEnum",
            BackingTypeName: "int",
            MemberNames: new EquatableArray<string>(ImmutableArray.Create("Pending", "Active", "Completed")),
            IsReferenceType: false,
            CustomExceptionType: "global::System.InvalidOperationException");

        var code = SmartEnumGenerator.GenerateSmartEnum(info).Replace("\r\n", "\n");

        code.Should().Contain("namespace TestNamespace;\n");
        code.Should().Contain("readonly partial record struct StatusEnum :");
        code.Should().Contain("All = global::System.Array.AsReadOnly(new StatusEnum[] { Pending, Active, Completed });");
        code.Should().Contain("if (global::System.Collections.Generic.EqualityComparer<int>.Default.Equals(item.Value, value))");
        code.Should().Contain("throw new global::System.InvalidOperationException($\"No StatusEnum found with value {value}\");");
        code.Should().Contain("throw new global::System.InvalidOperationException($\"No StatusEnum found with name '{name}'\");");

        // Pattern matching
        code.Should().Contain("public TResult Match<TResult>(global::System.Func<TResult> whenPending, global::System.Func<TResult> whenActive, global::System.Func<TResult> whenCompleted)");
        code.Should().Contain("public TResult Map<TResult>(global::System.Func<StatusEnum, TResult> whenPending, global::System.Func<StatusEnum, TResult> whenActive, global::System.Func<StatusEnum, TResult> whenCompleted)");
        code.Should().Contain("public void Switch(global::System.Action whenPending, global::System.Action whenActive, global::System.Action whenCompleted)");

        // TryFormat
        code.Should().Contain("var nameSpan = global::System.MemoryExtensions.AsSpan(Name ?? string.Empty);");
        code.Should().Contain("if (nameSpan.Length <= destination.Length)");

        code.Should().EndWith("}\n\n");
    }

    [Fact]
    public void GenerateSmartEnum_WithReferenceTypeAndNoMembers_Generated()
    {
        var info = new SmartEnumTypeInfo(
            Namespace: "",
            TypeName: "EmptyRefEnum",
            BackingTypeName: "string",
            MemberNames: new EquatableArray<string>(ImmutableArray<string>.Empty),
            IsReferenceType: true,
            CustomExceptionType: null);

        var code = SmartEnumGenerator.GenerateSmartEnum(info).Replace("\r\n", "\n");

        code.Should().NotContain("namespace ;");
        code.Should().Contain("All = global::System.Array.AsReadOnly(global::System.Array.Empty<EmptyRefEnum>());");
        code.Should().Contain("if (item.Value is not null && item.Value.Equals(value))");
        code.Should().Contain("throw new global::System.ArgumentException($\"No EmptyRefEnum found with value {value}\", nameof(value));");
        code.Should().Contain("throw new global::System.ArgumentException($\"No EmptyRefEnum found with name {name}\", nameof(name));");

        // No pattern matching when no members
        code.Should().NotContain("public TResult Match");
        code.Should().NotContain("public TResult Map");
        code.Should().NotContain("public void Switch");

        // Equality for reference type
        code.Should().Contain("return _value is not null ? _value.Equals(other._value) : other._value is null;");
        code.Should().Contain("return _value is not null ? _value.GetHashCode() : 0;");

        // DP-FIND-002: Json converter for SmartEnum<string> must use reader.GetString() rather than TryParse(reader.ValueSpan)
        code.Should().NotContain("EmptyRefEnum.TryParse(reader.ValueSpan");
        code.Should().Contain("var stringValue = reader.GetString();");
        code.Should().Contain("if (EmptyRefEnum.TryCreate(stringValue, out var result, out var err)) return result;");

        code.Should().EndWith("}\n\n");
    }

    [Fact]
    public void GenerateSmartEnum_StringBacked_EmitsValidJsonConverterWithoutUtf8SpanParsable()
    {
        var info = new SmartEnumTypeInfo(
            Namespace: "TestNamespace",
            TypeName: "SeverityLevel",
            BackingTypeName: "string",
            MemberNames: new EquatableArray<string>(ImmutableArray.Create("Low", "High")),
            IsReferenceType: true,
            CustomExceptionType: null);

        var code = SmartEnumGenerator.GenerateSmartEnum(info).Replace("\r\n", "\n");

        code.Should().NotContain("SeverityLevel.TryParse(reader.ValueSpan");
        code.Should().Contain("var stringValue = reader.GetString();");
        code.Should().Contain("if (SeverityLevel.TryCreate(stringValue, out var result, out var err)) return result;");
    }
}


