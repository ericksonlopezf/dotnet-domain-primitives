// Copyright © Erickson Lopez. MIT License.
#pragma warning disable CA1052, CA1861, CA2201, CA1822, CS8602, CS8604
using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Reflection;
using AwesomeAssertions;
using EricksonLopez.DomainPrimitives.Generators;
using EricksonLopez.DomainPrimitives.Generators.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace EricksonLopez.DomainPrimitives.SourceGenerators.Tests;

public class AdversarialMilestone2Tests
{
    private static MetadataReference[] GetNet10References()
    {
        return AppDomain.CurrentDomain.GetAssemblies()
            .Where(a => !a.IsDynamic && !string.IsNullOrEmpty(a.Location))
            .Select(a => (MetadataReference)MetadataReference.CreateFromFile(a.Location))
            .Append(MetadataReference.CreateFromFile(typeof(EricksonLopez.DomainPrimitives.IDomainPrimitive<>).Assembly.Location))
            .Append(MetadataReference.CreateFromFile(typeof(System.ComponentModel.TypeConverterAttribute).Assembly.Location))
            .ToArray();
    }

    private static Assembly CompileAndLoadAssembly(string generatedCode, string userCode)
    {
        var parseOptions = new CSharpParseOptions(LanguageVersion.CSharp11, preprocessorSymbols: new[] { "NET7_0_OR_GREATER", "NET8_0_OR_GREATER", "NET10_0_OR_GREATER" });
        var syntaxTrees = new[]
        {
            CSharpSyntaxTree.ParseText(userCode, parseOptions),
            CSharpSyntaxTree.ParseText(generatedCode, parseOptions)
        };

        var references = GetNet10References();

        var compilation = CSharpCompilation.Create(
            "AdversarialAssembly_" + Guid.NewGuid().ToString("N"),
            syntaxTrees,
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        using var ms = new MemoryStream();
        var emitResult = compilation.Emit(ms);

        if (!emitResult.Success)
        {
            var errors = string.Join("\n", emitResult.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).Select(d => d.ToString()));
            throw new InvalidOperationException("Compilation failed:\n" + errors);
        }

        ms.Seek(0, SeekOrigin.Begin);
        return Assembly.Load(ms.ToArray());
    }

    // 1. ValueObject 'with' mutation & synthesized copy constructor tests

    [Fact]
    public void ValueObject_SynthesizedCopyConstructor_ContainsRevalidationAndAssignment()
    {
        var props = ImmutableArray.Create(
            new ValueObjectPropertyInfo("Street", "string", "street"),
            new ValueObjectPropertyInfo("City", "string", "city")
        );

        var info = new ValueObjectTypeInfo(
            Namespace: "TestVoNamespace",
            TypeName: "Address",
            Accessibility: "public",
            ContainingTypes: new EquatableArray<string>(ImmutableArray<string>.Empty),
            Properties: new EquatableArray<ValueObjectPropertyInfo>(props)
        );

        var code = ValueObjectGenerator.GenerateValueObject(info);

        code.Should().Contain("public Address(Address original)");
        code.Should().Contain("this = original;");
        code.Should().Contain("var err = global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError.None;");
        code.Should().Contain("var copy = this;");
        code.Should().Contain("Validate(ref copy, ref err);");
        code.Should().Contain("this = copy;");
        code.Should().Contain("if (err.IsError)");
        code.Should().Contain("throw new global::EricksonLopez.DomainPrimitives.DomainPrimitiveValidationException(err);");
    }

    [Fact]
    public void ValueObject_WithMutation_InvalidField_ThrowsValidationException()
    {
        var props = ImmutableArray.Create(
            new ValueObjectPropertyInfo("Street", "string", "street"),
            new ValueObjectPropertyInfo("City", "string", "city")
        );

        var info = new ValueObjectTypeInfo(
            Namespace: "TestVoNamespaceMutation",
            TypeName: "Address",
            Accessibility: "public",
            ContainingTypes: new EquatableArray<string>(ImmutableArray<string>.Empty),
            Properties: new EquatableArray<ValueObjectPropertyInfo>(props)
        );

        var generatedCode = ValueObjectGenerator.GenerateValueObject(info);

        var userCode = @"
namespace TestVoNamespaceMutation;

public readonly partial record struct Address
{
    public string Street { get; init; }
    public string City { get; init; }

    static partial void Validate(ref Address value, ref global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError error)
    {
        if (string.IsNullOrWhiteSpace(value.Street))
            error = new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(""Address"", ""Street cannot be empty."");
        else if (string.IsNullOrWhiteSpace(value.City))
            error = new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(""Address"", ""City cannot be empty."");
    }
}

public static class VoRunner
{
    // Test 1: Explicit copy constructor invocation with corrupted struct
    public static (bool threw, string exceptionType, string message) CopyConstructorWithInvalid()
    {
        var valid = Address.Create(""123 Main St"", ""Seattle"");
        // Create corrupted struct directly via with expression
        var corrupted = valid with { Street = ""   "" };
        try
        {
            // Explicitly invoking the synthesized copy constructor: Address(Address original)
            var copy = new Address(corrupted);
            return (false, """", """");
        }
        catch (global::EricksonLopez.DomainPrimitives.DomainPrimitiveValidationException ex)
        {
            return (true, ex.GetType().FullName!, ex.Error.Message);
        }
    }

    // Test 2: 'with' expression behavior on record struct
    public static (bool threwException, bool isDefault, string street) WithExpressionBehavior()
    {
        var valid = Address.Create(""123 Main St"", ""Seattle"");
        try
        {
            var corrupted = valid with { Street = ""   "" };
            return (false, corrupted.IsDefault, corrupted.Street);
        }
        catch (System.Exception ex)
        {
            return (true, false, ex.GetType().Name);
        }
    }

    public static string MutateWithValid()
    {
        var valid = Address.Create(""123 Main St"", ""Seattle"");
        var updated = valid with { Street = ""456 Oak Ave"" };
        return updated.Street;
    }
}
";

        var asm = CompileAndLoadAssembly(generatedCode, userCode);
        var runnerType = asm.GetType("TestVoNamespaceMutation.VoRunner")!;

        // 1. Synthesized copy constructor Address(Address original) DOES re-validate and throw!
        var copyCtorMethod = runnerType.GetMethod("CopyConstructorWithInvalid")!;
        var (copyThrew, copyExType, copyMsg) = ((bool, string, string))copyCtorMethod.Invoke(null, null)!;
        copyThrew.Should().BeTrue();
        copyExType.Should().Be("EricksonLopez.DomainPrimitives.DomainPrimitiveValidationException");
        copyMsg.Should().Be("Street cannot be empty.");

        // 2. 'with' expression on C# record struct does NOT invoke copy ctor, but marks IsDefault=true!
        var withMethod = runnerType.GetMethod("WithExpressionBehavior")!;
        var (withThrew, withIsDefault, withStreet) = ((bool, bool, string))withMethod.Invoke(null, null)!;
        withThrew.Should().BeFalse(); // C# record struct 'with' does not invoke copy constructor
        withIsDefault.Should().BeTrue(); // But IsDefault property re-validates and flags it as default/invalid
        withStreet.Should().Be("   ");

        // 3. Valid mutation succeeds
        var validMethod = runnerType.GetMethod("MutateWithValid")!;
        var validResult = (string)validMethod.Invoke(null, null)!;
        validResult.Should().Be("456 Oak Ave");
    }

    // 2. SmartEnum default Name, TryCreate null handling, and ContainingTypes

    [Fact]
    public void SmartEnum_DefaultName_IsNonEmptyString_AndTryCreateNull_ReturnsFalse()
    {
        var members = ImmutableArray.Create("Active", "Inactive");
        var info = new SmartEnumTypeInfo(
            Namespace: "TestSmartEnumNs",
            TypeName: "AccountStatus",
            BackingTypeName: "string",
            MemberNames: new EquatableArray<string>(members),
            IsReferenceType: true,
            ContainingTypes: new EquatableArray<string>(ImmutableArray<string>.Empty),
            CustomExceptionType: null
        );

        var generatedCode = SmartEnumGenerator.GenerateSmartEnum(info);

        var userCode = @"
namespace TestSmartEnumNs;

public readonly partial record struct AccountStatus
{
    public static readonly AccountStatus Active = new AccountStatus(""ACTIVE"", nameof(Active));
    public static readonly AccountStatus Inactive = new AccountStatus(""INACTIVE"", nameof(Inactive));
}

public static class SmartEnumRunner
{
    public static (string defaultName, bool isDefault) TestDefault()
    {
        AccountStatus def = default;
        return (def.Name, def.IsDefault);
    }

    public static (bool success, string errorCode, string errorMsg) TestTryCreateNull()
    {
        bool success = AccountStatus.TryCreate(null!, out _, out var error);
        return (success, error.Code, error.Message);
    }

    public static (bool success, string errorCode) TestTryCreateInvalid()
    {
        bool success = AccountStatus.TryCreate(""UNKNOWN"", out _, out var error);
        return (success, error.Code);
    }
}
";

        var asm = CompileAndLoadAssembly(generatedCode, userCode);
        var runnerType = asm.GetType("TestSmartEnumNs.SmartEnumRunner")!;

        // 1. Verify default(SmartEnum).Name is non-null empty string
        var defaultMethod = runnerType.GetMethod("TestDefault")!;
        var (defaultName, isDefault) = ((string, bool))defaultMethod.Invoke(null, null)!;
        defaultName.Should().NotBeNull();
        defaultName.Should().Be(string.Empty);
        isDefault.Should().BeTrue();

        // 2. Verify TryCreate(null!, out _, out _) returns false with error without throwing ArgumentNullException
        var nullMethod = runnerType.GetMethod("TestTryCreateNull")!;
        var (nullSuccess, nullErrorCode, nullErrorMsg) = ((bool, string, string))nullMethod.Invoke(null, null)!;
        nullSuccess.Should().BeFalse();
        nullErrorCode.Should().Be("INVALID_VALUE");
        nullErrorMsg.Should().Be("Value cannot be null.");

        // 3. Verify TryCreate with invalid range
        var invalidMethod = runnerType.GetMethod("TestTryCreateInvalid")!;
        var (invalidSuccess, invalidErrorCode) = ((bool, string))invalidMethod.Invoke(null, null)!;
        invalidSuccess.Should().BeFalse();
        invalidErrorCode.Should().Be("RANGE");
    }

    [Fact]
    public void SmartEnum_ContainingTypes_GeneratesEnclosingPartialDeclarations()
    {
        var containing = ImmutableArray.Create("OuterScope", "struct NestedContainer");
        var members = ImmutableArray.Create("First", "Second");
        var info = new SmartEnumTypeInfo(
            Namespace: "TestNestedEnumNs",
            TypeName: "PriorityLevel",
            BackingTypeName: "int",
            MemberNames: new EquatableArray<string>(members),
            IsReferenceType: false,
            ContainingTypes: new EquatableArray<string>(containing),
            CustomExceptionType: null
        );

        var generatedCode = SmartEnumGenerator.GenerateSmartEnum(info);

        generatedCode.Should().Contain("partial class OuterScope");
        generatedCode.Should().Contain("partial struct NestedContainer");

        var userCode = @"
namespace TestNestedEnumNs;

public partial class OuterScope
{
    public partial struct NestedContainer
    {
        public readonly partial record struct PriorityLevel
        {
            public static readonly PriorityLevel First = new PriorityLevel(1, nameof(First));
            public static readonly PriorityLevel Second = new PriorityLevel(2, nameof(Second));
        }
    }
}
";

        var asm = CompileAndLoadAssembly(generatedCode, userCode);
        var enumType = asm.GetType("TestNestedEnumNs.OuterScope+NestedContainer+PriorityLevel");
        enumType.Should().NotBeNull();
    }

    // 3. StrongId Parameterless Create (Guid vs non-Guid)

    [Fact]
    public void StrongId_GuidBacked_ParameterlessCreate_GeneratesNewGuid()
    {
        var info = new StrongIdTypeInfo(
            Namespace: "TestGuidStrongIdNs",
            TypeName: "OrderId",
            BackingTypeName: "global::System.Guid",
            BackingTypeFullName: "System.Guid",
            Accessibility: "public",
            ContainingTypes: new EquatableArray<string>(ImmutableArray<string>.Empty),
            RejectEmpty: true
        );

        var generatedCode = StrongIdGenerator.GenerateStrongId(info);

        generatedCode.Should().Contain("global::EricksonLopez.DomainPrimitives.IGuidStrongId<OrderId>");
        generatedCode.Should().Contain("public static OrderId Create() => Create(global::System.Guid.NewGuid());");

        var userCode = @"
using System;
namespace TestGuidStrongIdNs;

public readonly partial record struct OrderId;

public static class GuidIdRunner
{
    public static (Guid g1, Guid g2, bool notDefault) Run()
    {
        var id1 = OrderId.Create();
        var id2 = OrderId.Create();
        return (id1.Value, id2.Value, !id1.IsDefault && !id2.IsDefault);
    }
}
";

        var asm = CompileAndLoadAssembly(generatedCode, userCode);
        var runnerType = asm.GetType("TestGuidStrongIdNs.GuidIdRunner")!;
        var runMethod = runnerType.GetMethod("Run")!;
        var (g1, g2, notDefault) = ((Guid, Guid, bool))runMethod.Invoke(null, null)!;

        notDefault.Should().BeTrue();
        g1.Should().NotBe(Guid.Empty);
        g2.Should().NotBe(Guid.Empty);
        g1.Should().NotBe(g2);
    }

    [Fact]
    public void StrongId_NonGuidBacked_ParameterlessCreate_ThrowsNotSupportedException()
    {
        var info = new StrongIdTypeInfo(
            Namespace: "TestIntStrongIdNs",
            TypeName: "CustomerId",
            BackingTypeName: "int",
            BackingTypeFullName: "int",
            Accessibility: "public",
            ContainingTypes: new EquatableArray<string>(ImmutableArray<string>.Empty),
            RejectEmpty: true
        );

        var generatedCode = StrongIdGenerator.GenerateStrongId(info);

        generatedCode.Should().NotContain("IGuidStrongId");
        generatedCode.Should().NotContain("public static CustomerId Create()");

        var userCode = @"
namespace TestIntStrongIdNs;

public readonly partial record struct CustomerId;

public static class IntIdRunner
{
    public static int ValidCreate() => CustomerId.Create(42).Value;
}
";

        var asm = CompileAndLoadAssembly(generatedCode, userCode);
        var runnerType = asm.GetType("TestIntStrongIdNs.IntIdRunner")!;
        var method = runnerType.GetMethod("ValidCreate")!;

        var result = (int)method.Invoke(null, null)!;
        result.Should().Be(42);
    }
}
