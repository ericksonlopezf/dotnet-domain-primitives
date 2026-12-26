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

public class Milestone3FeatureTests
{
    private static string GetAbstractionsDllPath()
    {
        var config = AppContext.BaseDirectory.Contains("Release") ? "Release" : "Debug";
        var path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, $"../../../../../src/EricksonLopez.DomainPrimitives.Abstractions/bin/{config}/net10.0/EricksonLopez.DomainPrimitives.Abstractions.dll"));
        if (!File.Exists(path))
        {
            var fallback = config == "Release" ? "Debug" : "Release";
            path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, $"../../../../../src/EricksonLopez.DomainPrimitives.Abstractions/bin/{fallback}/net10.0/EricksonLopez.DomainPrimitives.Abstractions.dll"));
        }
        return path;
    }

    private static MetadataReference[] GetNet10References()
    {
        var abstractionsDll = GetAbstractionsDllPath();
        return AppDomain.CurrentDomain.GetAssemblies()
            .Where(a => !a.IsDynamic && !string.IsNullOrEmpty(a.Location))
            .Select(a => (MetadataReference)MetadataReference.CreateFromFile(a.Location))
            .Append(MetadataReference.CreateFromFile(abstractionsDll))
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
            "Milestone3Assembly_" + Guid.NewGuid().ToString("N"),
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

        try
        {
            var abstractionsDll = GetAbstractionsDllPath();
            Assembly.LoadFrom(abstractionsDll);
        }
        catch
        {
            // Already loaded in AppDomain
        }
        ms.Seek(0, SeekOrigin.Begin);
        return Assembly.Load(ms.ToArray());
    }

    [Fact]
    public void REM016_EmailAttribute_DefaultMaxLength_Is254()
    {
        var userCode = @"
using EricksonLopez.DomainPrimitives;

namespace TestM3Namespace;

public static class EmailAttrRunner
{
    public static int GetDefaultMaxLength() => new EmailAttribute().MaxLength;
}
";
        var asm = CompileAndLoadAssembly("// no generated code", userCode);
        var runner = asm.GetType("TestM3Namespace.EmailAttrRunner")!;
        var maxLen = (int)runner.GetMethod("GetDefaultMaxLength")!.Invoke(null, null)!;
        maxLen.Should().Be(254);
    }

    [Fact]
    public void REM016_EmailPrimitive_MaxLength254_EnforcedAtRuntime()
    {
        var info = new StringPrimitiveTypeInfo(
            Namespace: "TestM3Namespace",
            TypeName: "UserEmail",
            Accessibility: "public",
            ContainingTypes: new EquatableArray<string>(ImmutableArray<string>.Empty),
            Trim: true,
            TrimStart: false,
            TrimEnd: false,
            LowerCase: true,
            UpperCase: false,
            NormalizeWhitespace: false,
            MinLength: null,
            MaxLength: 254,
            ExactLength: null,
            NotEmpty: true,
            RegexPatterns: new EquatableArray<RegexInfo>(ImmutableArray<RegexInfo>.Empty),
            DomainShortcut: "Email",
            HasCustomValidator: false,
            AllowedSchemes: default,
            CustomExceptionType: null,
            CustomValidators: new EquatableArray<string>(ImmutableArray<string>.Empty),
            Normalizers: new EquatableArray<string>(ImmutableArray<string>.Empty)
        );

        var generatedCode = StringPrimitiveGenerator.GenerateStringPrimitive(info);
        var userCode = @"
namespace TestM3Namespace;

public readonly partial record struct UserEmail;

public static class UserEmailRunner
{
    public static (bool success, string code) TryCreate(string value)
    {
        var ok = UserEmail.TryCreate(value, out _, out var err);
        return (ok, err.Code ?? string.Empty);
    }
}
";

        var asm = CompileAndLoadAssembly(generatedCode, userCode);
        var runner = asm.GetType("TestM3Namespace.UserEmailRunner")!;
        var tryCreateMethod = runner.GetMethod("TryCreate")!;

        // 254 chars -> Should pass
        var domain = "@example.com";
        var localPart = new string('a', 254 - domain.Length);
        var email254 = localPart + domain;
        email254.Length.Should().Be(254);

        var (ok254, _) = ((bool, string))tryCreateMethod.Invoke(null, new object[] { email254 })!;
        ok254.Should().BeTrue();

        // 255 chars -> Should fail with LENGTH error
        var email255 = "a" + email254;
        email255.Length.Should().Be(255);
        var (ok255, code255) = ((bool, string))tryCreateMethod.Invoke(null, new object[] { email255 })!;
        ok255.Should().BeFalse();
        code255.Should().Be("LENGTH");
    }

    [Fact]
    public void REM012_StringPrimitive_TryCreate_AcceptsNullableString_ReturnsNullInput()
    {
        var info = new StringPrimitiveTypeInfo(
            Namespace: "TestM3Namespace",
            TypeName: "NullableInputStr",
            Accessibility: "public",
            ContainingTypes: new EquatableArray<string>(ImmutableArray<string>.Empty),
            Trim: false,
            TrimStart: false,
            TrimEnd: false,
            LowerCase: false,
            UpperCase: false,
            NormalizeWhitespace: false,
            MinLength: 1,
            MaxLength: 50,
            ExactLength: null,
            NotEmpty: true,
            RegexPatterns: new EquatableArray<RegexInfo>(ImmutableArray<RegexInfo>.Empty),
            DomainShortcut: null,
            HasCustomValidator: false,
            AllowedSchemes: default,
            CustomExceptionType: null,
            CustomValidators: new EquatableArray<string>(ImmutableArray<string>.Empty),
            Normalizers: new EquatableArray<string>(ImmutableArray<string>.Empty)
        );

        var generatedCode = StringPrimitiveGenerator.GenerateStringPrimitive(info);
        var userCode = @"
namespace TestM3Namespace;

public readonly partial record struct NullableInputStr;

public static class NullableInputRunner
{
    public static (bool success, string code) TryCreateNull()
    {
        string? nullStr = null;
        var ok = NullableInputStr.TryCreate(nullStr, out _, out var err);
        return (ok, err.Code ?? string.Empty);
    }
}
";

        var asm = CompileAndLoadAssembly(generatedCode, userCode);
        var runner = asm.GetType("TestM3Namespace.NullableInputRunner")!;
        var (ok, code) = ((bool, string))runner.GetMethod("TryCreateNull")!.Invoke(null, null)!;
        ok.Should().BeFalse();
        code.Should().Be("NULL_INPUT");
    }

    [Fact]
    public void REM002_StringPrimitive_CustomNormalizer_ExecutesBeforeValidation()
    {
        var info = new StringPrimitiveTypeInfo(
            Namespace: "TestM3Namespace",
            TypeName: "NormalizedPhone",
            Accessibility: "public",
            ContainingTypes: new EquatableArray<string>(ImmutableArray<string>.Empty),
            Trim: true,
            TrimStart: false,
            TrimEnd: false,
            LowerCase: false,
            UpperCase: false,
            NormalizeWhitespace: false,
            MinLength: 10,
            MaxLength: 10,
            ExactLength: 10,
            NotEmpty: true,
            RegexPatterns: new EquatableArray<RegexInfo>(ImmutableArray<RegexInfo>.Empty),
            DomainShortcut: null,
            HasCustomValidator: false,
            AllowedSchemes: default,
            CustomExceptionType: null,
            CustomValidators: new EquatableArray<string>(ImmutableArray<string>.Empty),
            Normalizers: new EquatableArray<string>(ImmutableArray.Create("global::TestM3Namespace.DigitsOnlyNormalizer"))
        );

        var generatedCode = StringPrimitiveGenerator.GenerateStringPrimitive(info);
        var userCode = @"
using System.Text.RegularExpressions;
using EricksonLopez.DomainPrimitives;

namespace TestM3Namespace;

public sealed class DigitsOnlyNormalizer : INormalizer<string>
{
    public static string Normalize(string value) => Regex.Replace(value, @""[^\d]"", """");
}

public readonly partial record struct NormalizedPhone;

public static class NormalizedPhoneRunner
{
    public static (bool success, string value) TryCreate(string input)
    {
        var ok = NormalizedPhone.TryCreate(input, out var res, out _);
        return (ok, ok ? res.Value : string.Empty);
    }
}
";

        var asm = CompileAndLoadAssembly(generatedCode, userCode);
        var runner = asm.GetType("TestM3Namespace.NormalizedPhoneRunner")!;
        var (ok, value) = ((bool, string))runner.GetMethod("TryCreate")!.Invoke(null, new object[] { "(555) 123-4567" })!;
        ok.Should().BeTrue();
        value.Should().Be("5551234567");
    }

    [Fact]
    public void REM001_StringPrimitive_CustomValidator_ReturnsCustomError()
    {
        var info = new StringPrimitiveTypeInfo(
            Namespace: "TestM3Namespace",
            TypeName: "ProfanityFilteredString",
            Accessibility: "public",
            ContainingTypes: new EquatableArray<string>(ImmutableArray<string>.Empty),
            Trim: false,
            TrimStart: false,
            TrimEnd: false,
            LowerCase: false,
            UpperCase: false,
            NormalizeWhitespace: false,
            MinLength: 1,
            MaxLength: 100,
            ExactLength: null,
            NotEmpty: true,
            RegexPatterns: new EquatableArray<RegexInfo>(ImmutableArray<RegexInfo>.Empty),
            DomainShortcut: null,
            HasCustomValidator: false,
            AllowedSchemes: default,
            CustomExceptionType: null,
            CustomValidators: new EquatableArray<string>(ImmutableArray.Create("global::TestM3Namespace.ProfanityValidator")),
            Normalizers: new EquatableArray<string>(ImmutableArray<string>.Empty)
        );

        var generatedCode = StringPrimitiveGenerator.GenerateStringPrimitive(info);
        var userCode = @"
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;

namespace TestM3Namespace;

public sealed class ProfanityValidator : ICustomValidator<string>
{
    public static PrimitiveError Validate(string value)
    {
        if (value.Contains(""forbidden""))
            return new PrimitiveError(""PROFANITY"", ""Contains forbidden words."");
        return PrimitiveError.None;
    }
}

public readonly partial record struct ProfanityFilteredString;

public static class ProfanityRunner
{
    public static (bool success, string code) TryCreate(string input)
    {
        var ok = ProfanityFilteredString.TryCreate(input, out _, out var err);
        return (ok, err.Code ?? string.Empty);
    }
}
";

        var asm = CompileAndLoadAssembly(generatedCode, userCode);
        var runner = asm.GetType("TestM3Namespace.ProfanityRunner")!;
        var tryCreate = runner.GetMethod("TryCreate")!;

        var (failOk, failCode) = ((bool, string))tryCreate.Invoke(null, new object[] { "this is forbidden" })!;
        failOk.Should().BeFalse();
        failCode.Should().Be("PROFANITY");

        var (passOk, _) = ((bool, string))tryCreate.Invoke(null, new object[] { "this is clean" })!;
        passOk.Should().BeTrue();
    }

    [Fact]
    public void REM001_NumericPrimitive_CustomValidator_ReturnsCustomError()
    {
        var info = new NumericPrimitiveTypeInfo(
            Namespace: "TestM3Namespace",
            TypeName: "EvenInteger",
            BackingTypeName: "int",
            Accessibility: "public",
            ContainingTypes: new EquatableArray<string>(ImmutableArray<string>.Empty),
            AllowAddition: true,
            AllowSubtraction: true,
            AllowScalarMultiplication: false,
            AllowScalarDivision: false,
            AllowNegation: false,
            RangeMin: null,
            RangeMax: null,
            RangeMinExclusive: false,
            RangeMaxExclusive: false,
            DomainShortcut: null,
            Scale: null,
            RangeStringMin: null,
            RangeStringMax: null,
            CustomExceptionType: null,
            CustomValidators: new EquatableArray<string>(ImmutableArray.Create("global::TestM3Namespace.EvenValidator"))
        );

        var generatedCode = NumericPrimitiveGenerator.GenerateNumericPrimitive(info);
        var userCode = @"
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;

namespace TestM3Namespace;

public sealed class EvenValidator : ICustomValidator<int>
{
    public static PrimitiveError Validate(int value)
    {
        if (value % 2 != 0)
            return new PrimitiveError(""MUST_BE_EVEN"", ""Value must be an even integer."");
        return PrimitiveError.None;
    }
}

public readonly partial record struct EvenInteger;

public static class EvenIntegerRunner
{
    public static (bool success, string code) TryCreate(int value)
    {
        var ok = EvenInteger.TryCreate(value, out _, out var err);
        return (ok, err.Code ?? string.Empty);
    }
}
";

        var asm = CompileAndLoadAssembly(generatedCode, userCode);
        var runner = asm.GetType("TestM3Namespace.EvenIntegerRunner")!;
        var tryCreate = runner.GetMethod("TryCreate")!;

        var (failOk, failCode) = ((bool, string))tryCreate.Invoke(null, new object[] { 5 })!;
        failOk.Should().BeFalse();
        failCode.Should().Be("MUST_BE_EVEN");

        var (passOk, _) = ((bool, string))tryCreate.Invoke(null, new object[] { 8 })!;
        passOk.Should().BeTrue();
    }

    [Fact]
    public void REM001_DatePrimitive_CustomValidator_ReturnsCustomError()
    {
        var info = new DatePrimitiveTypeInfo(
            Namespace: "TestM3Namespace",
            TypeName: "FutureDatePrimitive",
            BackingTypeName: "DateOnly",
            Accessibility: "public",
            ContainingTypes: new EquatableArray<string>(ImmutableArray<string>.Empty),
            Kind: "DateOnly",
            PastOnly: false,
            FutureOnly: false,
            MaxAge: null,
            DomainShortcut: null,
            CustomExceptionType: null,
            MinYear: null,
            AllowWeekends: true,
            CustomValidators: new EquatableArray<string>(ImmutableArray.Create("global::TestM3Namespace.NoWeekendsValidator"))
        );

        var generatedCode = DatePrimitiveGenerator.GenerateDatePrimitive(info);
        var userCode = @"
using System;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;

namespace TestM3Namespace;

public sealed class NoWeekendsValidator : ICustomValidator<DateOnly>
{
    public static PrimitiveError Validate(DateOnly value)
    {
        if (value.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            return new PrimitiveError(""NO_WEEKENDS"", ""Weekends are not allowed."");
        return PrimitiveError.None;
    }
}

public readonly partial record struct FutureDatePrimitive;

public static class FutureDateRunner
{
    public static (bool success, string code) TryCreate(DateOnly date)
    {
        var ok = FutureDatePrimitive.TryCreate(date, out _, out var err);
        return (ok, err.Code ?? string.Empty);
    }
}
";

        var asm = CompileAndLoadAssembly(generatedCode, userCode);
        var runner = asm.GetType("TestM3Namespace.FutureDateRunner")!;
        var tryCreate = runner.GetMethod("TryCreate")!;

        var sat = new DateOnly(2026, 10, 31);
        var (failOk, failCode) = ((bool, string))tryCreate.Invoke(null, new object[] { sat })!;
        failOk.Should().BeFalse();
        failCode.Should().Be("NO_WEEKENDS");

        var fri = new DateOnly(2026, 10, 30);
        var (passOk, _) = ((bool, string))tryCreate.Invoke(null, new object[] { fri })!;
        passOk.Should().BeTrue();
    }

    [Fact]
    public void REM003_DatePrimitive_BusinessDate_RejectsWeekendsByDefault()
    {
        var info = new DatePrimitiveTypeInfo(
            Namespace: "TestM3Namespace",
            TypeName: "CompanyBusinessDay",
            BackingTypeName: "DateOnly",
            Accessibility: "public",
            ContainingTypes: new EquatableArray<string>(ImmutableArray<string>.Empty),
            Kind: "DateOnly",
            PastOnly: false,
            FutureOnly: false,
            MaxAge: null,
            DomainShortcut: "BusinessDate",
            CustomExceptionType: null,
            MinYear: null,
            AllowWeekends: false,
            CustomValidators: new EquatableArray<string>(ImmutableArray<string>.Empty)
        );

        var generatedCode = DatePrimitiveGenerator.GenerateDatePrimitive(info);
        var userCode = @"
using System;

namespace TestM3Namespace;

public readonly partial record struct CompanyBusinessDay;

public static class BusinessDayRunner
{
    public static (bool success, string code) TryCreate(DateOnly date)
    {
        var ok = CompanyBusinessDay.TryCreate(date, out _, out var err);
        return (ok, err.Code ?? string.Empty);
    }
}
";

        var asm = CompileAndLoadAssembly(generatedCode, userCode);
        var runner = asm.GetType("TestM3Namespace.BusinessDayRunner")!;
        var tryCreate = runner.GetMethod("TryCreate")!;

        var sun = new DateOnly(2026, 11, 1);
        var (failOk, failCode) = ((bool, string))tryCreate.Invoke(null, new object[] { sun })!;
        failOk.Should().BeFalse();
        failCode.Should().Be("BUSINESS_DATE");

        var mon = new DateOnly(2026, 11, 2);
        var (passOk, _) = ((bool, string))tryCreate.Invoke(null, new object[] { mon })!;
        passOk.Should().BeTrue();
    }

    [Fact]
    public void REM002_StringPrimitive_IbanChecksum_Validated()
    {
        var info = new StringPrimitiveTypeInfo(
            Namespace: "TestM3Namespace",
            TypeName: "BankIban",
            Accessibility: "public",
            ContainingTypes: new EquatableArray<string>(ImmutableArray<string>.Empty),
            Trim: true,
            TrimStart: false,
            TrimEnd: false,
            LowerCase: false,
            UpperCase: true,
            NormalizeWhitespace: true,
            MinLength: 15,
            MaxLength: 34,
            ExactLength: null,
            NotEmpty: true,
            RegexPatterns: new EquatableArray<RegexInfo>(ImmutableArray<RegexInfo>.Empty),
            DomainShortcut: "IBAN",
            HasCustomValidator: false,
            AllowedSchemes: default,
            CustomExceptionType: null,
            CustomValidators: new EquatableArray<string>(ImmutableArray<string>.Empty),
            Normalizers: new EquatableArray<string>(ImmutableArray<string>.Empty)
        );

        var generatedCode = StringPrimitiveGenerator.GenerateStringPrimitive(info);
        var userCode = @"
namespace TestM3Namespace;

public readonly partial record struct BankIban;

public static class BankIbanRunner
{
    public static (bool success, string code) TryCreate(string iban)
    {
        var ok = BankIban.TryCreate(iban, out _, out var err);
        return (ok, err.Code ?? string.Empty);
    }
}
";

        var asm = CompileAndLoadAssembly(generatedCode, userCode);
        var runner = asm.GetType("TestM3Namespace.BankIbanRunner")!;
        var tryCreate = runner.GetMethod("TryCreate")!;

        var (validOk, _) = ((bool, string))tryCreate.Invoke(null, new object[] { "GB82WEST12345698765432" })!;
        validOk.Should().BeTrue();

        var (invalidOk, invalidCode) = ((bool, string))tryCreate.Invoke(null, new object[] { "GB00WEST12345698765432" })!;
        invalidOk.Should().BeFalse();
        invalidCode.Should().Be("CHECKSUM");
    }

    [Fact]
    public void REM002_StringPrimitive_IsbnChecksum_Validated()
    {
        var info = new StringPrimitiveTypeInfo(
            Namespace: "TestM3Namespace",
            TypeName: "BookIsbn",
            Accessibility: "public",
            ContainingTypes: new EquatableArray<string>(ImmutableArray<string>.Empty),
            Trim: true,
            TrimStart: false,
            TrimEnd: false,
            LowerCase: false,
            UpperCase: false,
            NormalizeWhitespace: false,
            MinLength: 10,
            MaxLength: 17,
            ExactLength: null,
            NotEmpty: true,
            RegexPatterns: new EquatableArray<RegexInfo>(ImmutableArray<RegexInfo>.Empty),
            DomainShortcut: "ISBN",
            HasCustomValidator: false,
            AllowedSchemes: default,
            CustomExceptionType: null,
            CustomValidators: new EquatableArray<string>(ImmutableArray<string>.Empty),
            Normalizers: new EquatableArray<string>(ImmutableArray<string>.Empty)
        );

        var generatedCode = StringPrimitiveGenerator.GenerateStringPrimitive(info);
        var userCode = @"
namespace TestM3Namespace;

public readonly partial record struct BookIsbn;

public static class BookIsbnRunner
{
    public static (bool success, string code) TryCreate(string isbn)
    {
        var ok = BookIsbn.TryCreate(isbn, out _, out var err);
        return (ok, err.Code ?? string.Empty);
    }
}
";

        var asm = CompileAndLoadAssembly(generatedCode, userCode);
        var runner = asm.GetType("TestM3Namespace.BookIsbnRunner")!;
        var tryCreate = runner.GetMethod("TryCreate")!;

        var (ok10, _) = ((bool, string))tryCreate.Invoke(null, new object[] { "0471958697" })!;
        ok10.Should().BeTrue();

        var (ok13, _) = ((bool, string))tryCreate.Invoke(null, new object[] { "9780306406157" })!;
        ok13.Should().BeTrue();

        var (invalidOk, invalidCode) = ((bool, string))tryCreate.Invoke(null, new object[] { "9780306406158" })!;
        invalidOk.Should().BeFalse();
        invalidCode.Should().Be("CHECKSUM");
    }

    [Fact]
    public void REM002_StringPrimitive_VinChecksum_Validated()
    {
        var info = new StringPrimitiveTypeInfo(
            Namespace: "TestM3Namespace",
            TypeName: "VehicleVin",
            Accessibility: "public",
            ContainingTypes: new EquatableArray<string>(ImmutableArray<string>.Empty),
            Trim: true,
            TrimStart: false,
            TrimEnd: false,
            LowerCase: false,
            UpperCase: true,
            NormalizeWhitespace: true,
            MinLength: 17,
            MaxLength: 17,
            ExactLength: 17,
            NotEmpty: true,
            RegexPatterns: new EquatableArray<RegexInfo>(ImmutableArray<RegexInfo>.Empty),
            DomainShortcut: "VIN",
            HasCustomValidator: false,
            AllowedSchemes: default,
            CustomExceptionType: null,
            CustomValidators: new EquatableArray<string>(ImmutableArray<string>.Empty),
            Normalizers: new EquatableArray<string>(ImmutableArray<string>.Empty)
        );

        var generatedCode = StringPrimitiveGenerator.GenerateStringPrimitive(info);
        var userCode = @"
namespace TestM3Namespace;

public readonly partial record struct VehicleVin;

public static class VehicleVinRunner
{
    public static (bool success, string code) TryCreate(string vin)
    {
        var ok = VehicleVin.TryCreate(vin, out _, out var err);
        return (ok, err.Code ?? string.Empty);
    }
}
";

        var asm = CompileAndLoadAssembly(generatedCode, userCode);
        var runner = asm.GetType("TestM3Namespace.VehicleVinRunner")!;
        var tryCreate = runner.GetMethod("TryCreate")!;

        var (validOk, _) = ((bool, string))tryCreate.Invoke(null, new object[] { "11111111111111111" })!;
        validOk.Should().BeTrue();

        var (invalidOk, invalidCode) = ((bool, string))tryCreate.Invoke(null, new object[] { "11111111211111111" })!;
        invalidOk.Should().BeFalse();
        invalidCode.Should().Be("CHECKSUM");
    }

    [Fact]
    public void REM001_StringPrimitive_MultipleStackedCustomValidators_CompileAndShortCircuit()
    {
        var info = new StringPrimitiveTypeInfo(
            Namespace: "TestM3Namespace",
            TypeName: "MultiValidatorString",
            Accessibility: "public",
            ContainingTypes: new EquatableArray<string>(ImmutableArray<string>.Empty),
            Trim: false,
            TrimStart: false,
            TrimEnd: false,
            LowerCase: false,
            UpperCase: false,
            NormalizeWhitespace: false,
            MinLength: 1,
            MaxLength: 100,
            ExactLength: null,
            NotEmpty: true,
            RegexPatterns: new EquatableArray<RegexInfo>(ImmutableArray<RegexInfo>.Empty),
            DomainShortcut: null,
            HasCustomValidator: false,
            AllowedSchemes: default,
            CustomExceptionType: null,
            CustomValidators: new EquatableArray<string>(ImmutableArray.Create(
                "global::TestM3Namespace.StringValidatorOne",
                "global::TestM3Namespace.StringValidatorTwo"
            )),
            Normalizers: new EquatableArray<string>(ImmutableArray<string>.Empty)
        );

        var generatedCode = StringPrimitiveGenerator.GenerateStringPrimitive(info);
        var userCode = @"
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;

namespace TestM3Namespace;

public sealed class StringValidatorOne : ICustomValidator<string>
{
    public static PrimitiveError Validate(string value)
    {
        if (value.Contains(""bad""))
            return new PrimitiveError(""ERR_ONE"", ""Failed validator one."");
        return PrimitiveError.None;
    }
}

public sealed class StringValidatorTwo : ICustomValidator<string>
{
    public static PrimitiveError Validate(string value)
    {
        if (value.Contains(""evil""))
            return new PrimitiveError(""ERR_TWO"", ""Failed validator two."");
        return PrimitiveError.None;
    }
}

public readonly partial record struct MultiValidatorString;

public static class MultiValidatorStringRunner
{
    public static (bool success, string code) TryCreate(string input)
    {
        var ok = MultiValidatorString.TryCreate(input, out _, out var err);
        return (ok, err.Code ?? string.Empty);
    }
}
";

        var asm = CompileAndLoadAssembly(generatedCode, userCode);
        var runner = asm.GetType("TestM3Namespace.MultiValidatorStringRunner")!;
        var tryCreate = runner.GetMethod("TryCreate")!;

        var (passOk, _) = ((bool, string))tryCreate.Invoke(null, new object[] { "clean string" })!;
        passOk.Should().BeTrue();

        var (failOneOk, failOneCode) = ((bool, string))tryCreate.Invoke(null, new object[] { "this is bad string" })!;
        failOneOk.Should().BeFalse();
        failOneCode.Should().Be("ERR_ONE");

        var (failTwoOk, failTwoCode) = ((bool, string))tryCreate.Invoke(null, new object[] { "this is evil string" })!;
        failTwoOk.Should().BeFalse();
        failTwoCode.Should().Be("ERR_TWO");
    }

    [Fact]
    public void REM001_NumericPrimitive_MultipleStackedCustomValidators_CompileAndShortCircuit()
    {
        var info = new NumericPrimitiveTypeInfo(
            Namespace: "TestM3Namespace",
            TypeName: "MultiValidatorNumeric",
            BackingTypeName: "int",
            Accessibility: "public",
            ContainingTypes: new EquatableArray<string>(ImmutableArray<string>.Empty),
            AllowAddition: true,
            AllowSubtraction: true,
            AllowScalarMultiplication: false,
            AllowScalarDivision: false,
            AllowNegation: false,
            RangeMin: null,
            RangeMax: null,
            RangeMinExclusive: false,
            RangeMaxExclusive: false,
            DomainShortcut: null,
            Scale: null,
            RangeStringMin: null,
            RangeStringMax: null,
            CustomExceptionType: null,
            CustomValidators: new EquatableArray<string>(ImmutableArray.Create(
                "global::TestM3Namespace.NumValidatorOne",
                "global::TestM3Namespace.NumValidatorTwo"
            ))
        );

        var generatedCode = NumericPrimitiveGenerator.GenerateNumericPrimitive(info);
        var userCode = @"
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;

namespace TestM3Namespace;

public sealed class NumValidatorOne : ICustomValidator<int>
{
    public static PrimitiveError Validate(int value)
    {
        if (value % 2 != 0)
            return new PrimitiveError(""ODD"", ""Must be even."");
        return PrimitiveError.None;
    }
}

public sealed class NumValidatorTwo : ICustomValidator<int>
{
    public static PrimitiveError Validate(int value)
    {
        if (value == 0)
            return new PrimitiveError(""ZERO"", ""Must not be zero."");
        return PrimitiveError.None;
    }
}

public readonly partial record struct MultiValidatorNumeric;

public static class MultiValidatorNumericRunner
{
    public static (bool success, string code) TryCreate(int value)
    {
        var ok = MultiValidatorNumeric.TryCreate(value, out _, out var err);
        return (ok, err.Code ?? string.Empty);
    }
}
";

        var asm = CompileAndLoadAssembly(generatedCode, userCode);
        var runner = asm.GetType("TestM3Namespace.MultiValidatorNumericRunner")!;
        var tryCreate = runner.GetMethod("TryCreate")!;

        var (passOk, _) = ((bool, string))tryCreate.Invoke(null, new object[] { 4 })!;
        passOk.Should().BeTrue();

        var (failOddOk, failOddCode) = ((bool, string))tryCreate.Invoke(null, new object[] { 3 })!;
        failOddOk.Should().BeFalse();
        failOddCode.Should().Be("ODD");

        var (failZeroOk, failZeroCode) = ((bool, string))tryCreate.Invoke(null, new object[] { 0 })!;
        failZeroOk.Should().BeFalse();
        failZeroCode.Should().Be("ZERO");
    }

    [Fact]
    public void REM001_DatePrimitive_MultipleStackedCustomValidators_CompileAndShortCircuit()
    {
        var info = new DatePrimitiveTypeInfo(
            Namespace: "TestM3Namespace",
            TypeName: "MultiValidatorDate",
            BackingTypeName: "DateOnly",
            Accessibility: "public",
            ContainingTypes: new EquatableArray<string>(ImmutableArray<string>.Empty),
            Kind: "DateOnly",
            PastOnly: false,
            FutureOnly: false,
            MaxAge: null,
            DomainShortcut: null,
            CustomExceptionType: null,
            MinYear: null,
            AllowWeekends: true,
            CustomValidators: new EquatableArray<string>(ImmutableArray.Create(
                "global::TestM3Namespace.DateValidatorOne",
                "global::TestM3Namespace.DateValidatorTwo"
            ))
        );

        var generatedCode = DatePrimitiveGenerator.GenerateDatePrimitive(info);
        var userCode = @"
using System;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;

namespace TestM3Namespace;

public sealed class DateValidatorOne : ICustomValidator<DateOnly>
{
    public static PrimitiveError Validate(DateOnly value)
    {
        if (value.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            return new PrimitiveError(""WEEKEND"", ""Weekends are not allowed."");
        return PrimitiveError.None;
    }
}

public sealed class DateValidatorTwo : ICustomValidator<DateOnly>
{
    public static PrimitiveError Validate(DateOnly value)
    {
        if (value.Year < 2020)
            return new PrimitiveError(""PAST_YEAR"", ""Year before 2020 is not allowed."");
        return PrimitiveError.None;
    }
}

public readonly partial record struct MultiValidatorDate;

public static class MultiValidatorDateRunner
{
    public static (bool success, string code) TryCreate(DateOnly date)
    {
        var ok = MultiValidatorDate.TryCreate(date, out _, out var err);
        return (ok, err.Code ?? string.Empty);
    }
}
";

        var asm = CompileAndLoadAssembly(generatedCode, userCode);
        var runner = asm.GetType("TestM3Namespace.MultiValidatorDateRunner")!;
        var tryCreate = runner.GetMethod("TryCreate")!;

        // 2026-05-04 is Monday -> pass
        var (passOk, _) = ((bool, string))tryCreate.Invoke(null, new object[] { new DateOnly(2026, 5, 4) })!;
        passOk.Should().BeTrue();

        // 2026-05-02 is Saturday -> fails validator one
        var (failWeekendOk, failWeekendCode) = ((bool, string))tryCreate.Invoke(null, new object[] { new DateOnly(2026, 5, 2) })!;
        failWeekendOk.Should().BeFalse();
        failWeekendCode.Should().Be("WEEKEND");

        // 2019-05-06 is Monday, but year < 2020 -> fails validator two
        var (failPastOk, failPastCode) = ((bool, string))tryCreate.Invoke(null, new object[] { new DateOnly(2019, 5, 6) })!;
        failPastOk.Should().BeFalse();
        failPastCode.Should().Be("PAST_YEAR");
    }
}

