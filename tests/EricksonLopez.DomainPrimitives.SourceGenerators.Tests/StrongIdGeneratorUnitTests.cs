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

public class StrongIdGeneratorUnitTests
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
    public void ExtractTypeInfo_NullWhenNotStrongIdOrUnsupportedType_BehavesAsExpected()
    {
        var source = @"
using System;
using EricksonLopez.DomainPrimitives;

namespace TestNamespace
{
    public record struct PlainStruct;

    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public record struct IgnoredStruct;

    [StrongId<double>]
    public readonly partial record struct DoubleId;

    [StrongId<short>]
    public readonly partial record struct ShortId;

    [StrongId<byte>]
    public readonly partial record struct ByteId;
}

namespace EricksonLopez.DomainPrimitives
{
    public class StrongIdAttribute<T> : System.Attribute {}
}";
        var model = CreateSemanticModel(source);
        var records = model.SyntaxTree.GetRoot().DescendantNodes().OfType<RecordDeclarationSyntax>().ToList();

        var plain = StrongIdGenerator.ExtractTypeInfo(model, records.First(r => r.Identifier.Text == "PlainStruct"), CancellationToken.None);
        plain.Should().BeNull();

        var obs = StrongIdGenerator.ExtractTypeInfo(model, records.First(r => r.Identifier.Text == "IgnoredStruct"), CancellationToken.None);
        obs.Should().BeNull();

        var dbl = StrongIdGenerator.ExtractTypeInfo(model, records.First(r => r.Identifier.Text == "DoubleId"), CancellationToken.None);
        dbl.Should().BeNull();

        var shrt = StrongIdGenerator.ExtractTypeInfo(model, records.First(r => r.Identifier.Text == "ShortId"), CancellationToken.None);
        shrt.Should().BeNull();

        var bte = StrongIdGenerator.ExtractTypeInfo(model, records.First(r => r.Identifier.Text == "ByteId"), CancellationToken.None);
        bte.Should().BeNull();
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

        var act = () => StrongIdGenerator.ExtractTypeInfo(model, syntax, cts.Token);
        act.Should().Throw<OperationCanceledException>();
    }

    [Fact]
    public void ExtractTypeInfo_MultiAttribute_FirstGenericStrongIdMatchesAndBreaks()
    {
        var source = @"
using System;
using EricksonLopez.DomainPrimitives;

namespace TestNamespace
{
    [StrongId<Guid>]
    [StrongId<double>]
    public readonly partial record struct MultiAttrId;

    [StrongId<Guid>(OtherProp = ""ignore"", RejectEmpty = true)]
    public readonly partial record struct NamedPropsId;
}

namespace EricksonLopez.DomainPrimitives
{
    public class StrongIdAttribute<T> : System.Attribute 
    { 
        public bool RejectEmpty { get; set; } 
        public string OtherProp { get; set; } 
    }
}";
        var model = CreateSemanticModel(source);
        var syntax = model.SyntaxTree.GetRoot().DescendantNodes().OfType<RecordDeclarationSyntax>().First();
        var info = StrongIdGenerator.ExtractTypeInfo(model, syntax, CancellationToken.None);
        info.Should().NotBeNull();
        info!.TypeName.Should().Be("MultiAttrId");
        info.BackingTypeName.Should().Be("Guid");
        info.BackingTypeFullName.Should().Be("System.Guid");

        var namedSyntax = model.SyntaxTree.GetRoot().DescendantNodes().OfType<RecordDeclarationSyntax>().First(r => r.Identifier.Text == "NamedPropsId");
        var namedInfo = StrongIdGenerator.ExtractTypeInfo(model, namedSyntax, CancellationToken.None);
        namedInfo.Should().NotBeNull();
        namedInfo!.RejectEmpty.Should().BeTrue();
    }

    [Fact]
    public void ExtractTypeInfo_GuidIntLongStringAndAccessibility_Extracted()
    {
        var source = @"
using System;
using EricksonLopez.DomainPrimitives;

[assembly: DomainPrimitivesDefaults(ExceptionType = typeof(System.ArgumentException))]

namespace TestNamespace
{
    [StrongId<Guid>]
    public readonly partial record struct CustomerId;

    [StrongId<int>(RejectEmpty = false)]
    internal readonly partial record struct OrderId;

    [StrongId<long>]
    protected readonly partial record struct SequenceId;

    [StrongId<string>]
    private readonly partial record struct CodeId;

    public class OuterClass
    {
        [StrongId<Guid>]
        protected internal readonly partial record struct ProtIntNestedId;

        [StrongId<Guid>]
        private protected readonly partial record struct PrivProtNestedId;
    }
}

namespace EricksonLopez.DomainPrimitives
{
    public class DomainPrimitivesDefaultsAttribute : System.Attribute { public System.Type ExceptionType { get; set; } }
    public class StrongIdAttribute<T> : System.Attribute { public bool RejectEmpty { get; set; } }
}";
        var model = CreateSemanticModel(source);
        var records = model.SyntaxTree.GetRoot().DescendantNodes().OfType<RecordDeclarationSyntax>().ToList();

        var guidId = StrongIdGenerator.ExtractTypeInfo(model, records.First(r => r.Identifier.Text == "CustomerId"), CancellationToken.None);
        guidId!.BackingTypeFullName.Should().Be("System.Guid");
        guidId.RejectEmpty.Should().BeTrue();
        guidId.CustomExceptionType.Should().Be("global::System.ArgumentException");
        guidId.Accessibility.Should().Be("public");

        var intId = StrongIdGenerator.ExtractTypeInfo(model, records.First(r => r.Identifier.Text == "OrderId"), CancellationToken.None);
        intId!.BackingTypeFullName.Should().Be("int");
        intId.RejectEmpty.Should().BeFalse();
        intId.Accessibility.Should().Be("internal");

        var longId = StrongIdGenerator.ExtractTypeInfo(model, records.First(r => r.Identifier.Text == "SequenceId"), CancellationToken.None);
        longId!.BackingTypeFullName.Should().Be("long");
        longId.Accessibility.Should().Be("protected");

        var strId = StrongIdGenerator.ExtractTypeInfo(model, records.First(r => r.Identifier.Text == "CodeId"), CancellationToken.None);
        strId!.BackingTypeFullName.Should().Be("string");
        strId.Accessibility.Should().Be("private");

        var protInt = StrongIdGenerator.ExtractTypeInfo(model, records.First(r => r.Identifier.Text == "ProtIntNestedId"), CancellationToken.None);
        protInt!.Accessibility.Should().Be("protected internal");
        protInt.ContainingTypes.Values.Should().Equal("class OuterClass");

        var privProt = StrongIdGenerator.ExtractTypeInfo(model, records.First(r => r.Identifier.Text == "PrivProtNestedId"), CancellationToken.None);
        privProt!.Accessibility.Should().Be("private protected");
    }

    [Fact]
    public void GenerateStrongId_GuidBackedWithDefaults_Generated()
    {
        var info = new StrongIdTypeInfo(
            Namespace: "TestNamespace",
            TypeName: "GuidStrongId",
            BackingTypeName: "Guid",
            BackingTypeFullName: "System.Guid",
            Accessibility: "public",
            ContainingTypes: new EquatableArray<string>(ImmutableArray<string>.Empty),
            RejectEmpty: true,
            CustomExceptionType: "global::System.InvalidOperationException");

        var code = StrongIdGenerator.GenerateStrongId(info).Replace("\r\n", "\n");

        code.Should().Contain("public readonly partial record struct GuidStrongId :");

        var expectedCreate =
            "    /// <summary>Creates a new, unique <see cref=\"GuidStrongId\"/> identifier wrapping a newly generated RFC 9562 Version 4 <see cref=\"global::System.Guid\"/>.</summary>\n" +
            "    /// <returns>A new <see cref=\"GuidStrongId\"/> instance.</returns>\n" +
            "    [global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]\n" +
            "    public static GuidStrongId Create() => Create(global::System.Guid.NewGuid());\n";
        code.Should().Contain(expectedCreate);

        code.Should().Contain("if (value == global::System.Guid.Empty)\n            return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"EMPTY\", \"GuidStrongId must not be empty.\");");
        code.Should().Contain("throw new global::System.InvalidOperationException(error.Message);");

        var expectedTryParseString =
            "    public static bool TryParse([global::System.Diagnostics.CodeAnalysis.NotNullWhen(true)] string? s, global::System.IFormatProvider? provider, out GuidStrongId result)\n" +
            "    {\n" +
            "        if (global::System.Guid.TryParse(s, out var parsed))\n" +
            "        {\n" +
            "            return TryCreate(parsed, out result, out _);\n" +
            "        }\n" +
            "        result = default;\n" +
            "        return false;\n" +
            "    }\n";
        code.Should().Contain(expectedTryParseString);

        var expectedTryParseSpan =
            "    public static bool TryParse(global::System.ReadOnlySpan<char> s, global::System.IFormatProvider? provider, out GuidStrongId result)\n" +
            "    {\n" +
            "        if (global::System.Guid.TryParse(s, out var parsed))\n" +
            "        {\n" +
            "            return TryCreate(parsed, out result, out _);\n" +
            "        }\n" +
            "        result = default;\n" +
            "        return false;\n" +
            "    }\n";
        code.Should().Contain(expectedTryParseSpan);

        var expectedTryParseUtf8 =
            "    public static bool TryParse(global::System.ReadOnlySpan<byte> utf8, global::System.IFormatProvider? provider, out GuidStrongId result)\n" +
            "    {\n" +
            "        if (global::System.Buffers.Text.Utf8Parser.TryParse(utf8, out global::System.Guid parsed, out int bytesConsumed) && bytesConsumed == utf8.Length)\n" +
            "        {\n" +
            "            return TryCreate(parsed, out result, out _);\n" +
            "        }\n";
        code.Should().Contain(expectedTryParseUtf8);

        code.Should().Contain("public string ToString(string? format, global::System.IFormatProvider? formatProvider = null)\n        => IsDefault ? string.Empty : _value.ToString(format, formatProvider);\n");
        code.Should().Contain("public static explicit operator global::System.Guid(GuidStrongId id) => id.Value;");
        code.Should().Contain("public static explicit operator GuidStrongId(global::System.Guid value) => Create(value);");
        code.Should().Contain("private sealed class GuidStrongIdDebugView");
    }

    [Fact]
    public void GenerateStrongId_IntegerBacked_Generated()
    {
        var info = new StrongIdTypeInfo(
            Namespace: "TestNamespace",
            TypeName: "IntStrongId",
            BackingTypeName: "int",
            BackingTypeFullName: "int",
            Accessibility: "internal",
            ContainingTypes: new EquatableArray<string>(ImmutableArray<string>.Empty),
            RejectEmpty: true,
            CustomExceptionType: null);

        var code = StrongIdGenerator.GenerateStrongId(info).Replace("\r\n", "\n");

        code.Should().Contain("internal readonly partial record struct IntStrongId :");
        code.Should().NotContain("public static IntStrongId Create()");

        code.Should().Contain("if (value == 0)\n            return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"EMPTY\", \"IntStrongId must not be empty.\");");
        code.Should().Contain("throw new global::EricksonLopez.DomainPrimitives.DomainPrimitiveValidationException(error);");

        var expectedTryParseString =
            "    public static bool TryParse([global::System.Diagnostics.CodeAnalysis.NotNullWhen(true)] string? s, global::System.IFormatProvider? provider, out IntStrongId result)\n" +
            "    {\n" +
            "        if (int.TryParse(s, provider, out var parsed))\n" +
            "        {\n" +
            "            return TryCreate(parsed, out result, out _);\n" +
            "        }\n" +
            "        result = default;\n" +
            "        return false;\n" +
            "    }\n";
        code.Should().Contain(expectedTryParseString);

        var expectedTryParseSpan =
            "    public static bool TryParse(global::System.ReadOnlySpan<char> s, global::System.IFormatProvider? provider, out IntStrongId result)\n" +
            "    {\n" +
            "        if (int.TryParse(s, provider, out var parsed))\n" +
            "        {\n" +
            "            return TryCreate(parsed, out result, out _);\n" +
            "        }\n" +
            "        result = default;\n" +
            "        return false;\n" +
            "    }\n";
        code.Should().Contain(expectedTryParseSpan);

        var expectedTryParseUtf8 =
            "    public static bool TryParse(global::System.ReadOnlySpan<byte> utf8, global::System.IFormatProvider? provider, out IntStrongId result)\n" +
            "    {\n" +
            "        if (int.TryParse(utf8, provider, out var parsed))\n" +
            "        {\n" +
            "            return TryCreate(parsed, out result, out _);\n" +
            "        }\n" +
            "        result = default;\n" +
            "        return false;\n" +
            "    }\n";
        code.Should().Contain(expectedTryParseUtf8);

        code.Should().Contain("public string ToString(string? format, global::System.IFormatProvider? formatProvider = null)\n        => IsDefault ? string.Empty : _value.ToString(format, formatProvider);\n");
        code.Should().Contain("return _value.TryFormat(destination, out charsWritten, format, provider);");
        code.Should().Contain("return _value.TryFormat(utf8Destination, out bytesWritten, format, provider);");
    }

    [Fact]
    public void GenerateStrongId_LongBacked_Generated()
    {
        var info = new StrongIdTypeInfo(
            Namespace: "TestNamespace",
            TypeName: "LongStrongId",
            BackingTypeName: "long",
            BackingTypeFullName: "long",
            Accessibility: "public",
            ContainingTypes: new EquatableArray<string>(ImmutableArray<string>.Empty),
            RejectEmpty: true,
            CustomExceptionType: null);

        var code = StrongIdGenerator.GenerateStrongId(info).Replace("\r\n", "\n");

        code.Should().Contain("public string ToString(string? format, global::System.IFormatProvider? formatProvider = null)\n        => IsDefault ? string.Empty : _value.ToString(format, formatProvider);\n");
        code.Should().Contain("if (long.TryParse(s, provider, out var parsed))");
        code.Should().Contain("if (long.TryParse(s, provider, out var parsed))");
        code.Should().Contain("if (long.TryParse(utf8, provider, out var parsed))");
    }

    [Fact]
    public void GenerateStrongId_StringBackedWithRejectEmptyFalse_Generated()
    {
        var info = new StrongIdTypeInfo(
            Namespace: "TestNamespace",
            TypeName: "StringStrongId",
            BackingTypeName: "string",
            BackingTypeFullName: "string",
            Accessibility: "public",
            ContainingTypes: new EquatableArray<string>(ImmutableArray<string>.Empty),
            RejectEmpty: false,
            CustomExceptionType: null);

        var code = StrongIdGenerator.GenerateStrongId(info).Replace("\r\n", "\n");

        code.Should().NotContain("public static StringStrongId Create()");
        code.Should().Contain("global::System.ArgumentNullException.ThrowIfNull(value);");
        code.Should().Contain("validationError = TryValidate(value);");
        code.Should().Contain("public static StringStrongId Empty { get => new(string.Empty); }");
        code.Should().Contain("if (s is not null)");
        code.Should().Contain("if (s.Length <= 4096)");
        code.Should().Contain("public override string ToString() => _value ?? string.Empty;");
        code.Should().Contain("public string ToString(string? format, global::System.IFormatProvider? formatProvider = null)\n        => _value ?? string.Empty;\n");
        code.Should().Contain("if (_value is null) { charsWritten = 0; return true; }");
        code.Should().Contain("public static explicit operator string(StringStrongId id) => id.Value;");
    }

    [Fact]
    public void GenerateStrongId_StringBackedWithRejectEmptyTrue_Generated()
    {
        var info = new StrongIdTypeInfo(
            Namespace: "TestNamespace",
            TypeName: "StrictStringStrongId",
            BackingTypeName: "string",
            BackingTypeFullName: "string",
            Accessibility: "public",
            ContainingTypes: new EquatableArray<string>(ImmutableArray<string>.Empty),
            RejectEmpty: true,
            CustomExceptionType: null);

        var code = StrongIdGenerator.GenerateStrongId(info).Replace("\r\n", "\n");

        code.Should().Contain("if (string.IsNullOrWhiteSpace(value))\n            return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"EMPTY\", \"StrictStringStrongId must not be empty.\");");
        code.Should().Contain("public static StrictStringStrongId Empty { get => default; }");
    }

    [Fact]
    public void GenerateStrongId_WithCustomValidator_EmitsValidatorCall()
    {
        var info = new StrongIdTypeInfo(
            Namespace: "TestNamespace",
            TypeName: "CustomStringId",
            BackingTypeName: "string",
            BackingTypeFullName: "string",
            Accessibility: "public",
            ContainingTypes: new EquatableArray<string>(ImmutableArray<string>.Empty),
            RejectEmpty: true,
            CustomExceptionType: null,
            CustomValidators: new EquatableArray<string>(ImmutableArray.Create("global::TestNamespace.MyValidator")));

        var code = StrongIdGenerator.GenerateStrongId(info).Replace("\r\n", "\n");

        code.Should().Contain("var customError = global::TestNamespace.MyValidator.Validate(value);");
        code.Should().Contain("if (customError.IsError)");
        code.Should().Contain("return customError;");
    }

    [Fact]
    public void GenerateStrongId_WithRejectEmptyFalse_AndCustomValidator_EmitsTryValidate()
    {
        var info = new StrongIdTypeInfo(
            Namespace: "TestNamespace",
            TypeName: "LenientCustomStringId",
            BackingTypeName: "string",
            BackingTypeFullName: "string",
            Accessibility: "public",
            ContainingTypes: new EquatableArray<string>(ImmutableArray<string>.Empty),
            RejectEmpty: false,
            CustomExceptionType: null,
            CustomValidators: new EquatableArray<string>(ImmutableArray.Create("global::TestNamespace.MyValidator")));

        var code = StrongIdGenerator.GenerateStrongId(info).Replace("\r\n", "\n");

        code.Should().Contain("private static global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError TryValidate(string value)");
        code.Should().NotContain("must not be empty");
        code.Should().Contain("var customError = global::TestNamespace.MyValidator.Validate(value);");
    }

    [Fact]
    public void GenerateStrongId_GuidBackedWithUuidVersion7_EmitsCreateVersion7AndTimestampOverload()
    {
        var info = new StrongIdTypeInfo(
            Namespace: "TestNamespace",
            TypeName: "SortableOrderId",
            BackingTypeName: "Guid",
            BackingTypeFullName: "System.Guid",
            Accessibility: "public",
            ContainingTypes: new EquatableArray<string>(ImmutableArray<string>.Empty),
            RejectEmpty: true,
            UuidVersion: 7);

        var code = StrongIdGenerator.GenerateStrongId(info).Replace("\r\n", "\n");

        code.Should().Contain("return Create(global::System.Guid.CreateVersion7());");
        code.Should().Contain("public static SortableOrderId Create(global::System.DateTimeOffset timestamp)");
        code.Should().Contain("return Create(global::System.Guid.CreateVersion7(timestamp));");
    }

    [Fact]
    public void DiagnosticGenerator_UuidVersion7OnIntStrongId_ReportsDP1005()
    {
        var source = @"
using EricksonLopez.DomainPrimitives;

namespace TestNamespace
{
    [StrongId<int>(UuidVersion = UuidVersion.V7)]
    public readonly partial record struct BadIntId;
}

namespace EricksonLopez.DomainPrimitives
{
    public enum UuidVersion { V4 = 4, V7 = 7 }
    public class StrongIdAttribute<T> : System.Attribute
    {
        public bool RejectEmpty { get; set; } = true;
        public UuidVersion UuidVersion { get; set; } = UuidVersion.V4;
    }
}";
        var syntaxTree = CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.CSharp12));
        var compilation = CSharpCompilation.Create(
            "TestAssembly",
            new[] { syntaxTree },
            Basic.Reference.Assemblies.Net80.References.All,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        GeneratorDriver driver = CSharpGeneratorDriver.Create(new GeneratorValidationDiagnosticsGenerator());
        driver = driver.RunGenerators(compilation);
        var diagnostics = driver.GetRunResult().Diagnostics;

        diagnostics.Should().ContainSingle(d => d.Id == "DP1005");
    }
}


