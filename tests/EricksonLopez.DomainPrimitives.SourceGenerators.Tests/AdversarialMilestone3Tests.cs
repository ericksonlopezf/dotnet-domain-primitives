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

/// <summary>
/// Empirical adversarial challenge tests for Milestone 3 remediation items:
/// - ADV-027: [CustomValidator&lt;T&gt;] rejection on TryCreate and throw on Create
/// - ADV-028: [Normalize&lt;T&gt;] execution prior to validation
/// - Checksums: ISO 13616 IBAN mod-97, ISBN-10/13, and ISO 3779 VIN pos-9 checksums
/// - ADV-031: [CountryCode], [LanguageCode], [CurrencyCode] non-alphabetic rejection
/// - REM-012: TryCreate(null!) returns false with NULL_INPUT without throwing
/// </summary>
public class AdversarialMilestone3Tests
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

    private static Assembly CompileWithSourceGenerator(IIncrementalGenerator generator, string userCode)
    {
        var parseOptions = new CSharpParseOptions(LanguageVersion.CSharp11, preprocessorSymbols: new[] { "NET7_0_OR_GREATER", "NET8_0_OR_GREATER", "NET10_0_OR_GREATER" });
        var userTree = CSharpSyntaxTree.ParseText(userCode, parseOptions);
        var references = GetNet10References();

        var initialCompilation = CSharpCompilation.Create(
            "AdvGenAssembly_" + Guid.NewGuid().ToString("N"),
            new[] { userTree },
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var driver = CSharpGeneratorDriver.Create(generator).WithUpdatedParseOptions(parseOptions);
        driver = driver.RunGenerators(initialCompilation);
        var runResult = driver.GetRunResult();

        var finalCompilation = initialCompilation.AddSyntaxTrees(runResult.GeneratedTrees);
        using var ms = new MemoryStream();
        var emitResult = finalCompilation.Emit(ms);
        if (!emitResult.Success)
        {
            var errors = string.Join("\n", emitResult.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).Select(d => d.ToString()));
            throw new InvalidOperationException("Source generator compilation failed:\n" + errors);
        }

        try
        {
            var abstractionsDll = GetAbstractionsDllPath();
            Assembly.LoadFrom(abstractionsDll);
        }
        catch
        {
            // Already loaded
        }

        ms.Seek(0, SeekOrigin.Begin);
        return Assembly.Load(ms.ToArray());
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
            "AdversarialM3Direct_" + Guid.NewGuid().ToString("N"),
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
            // Already loaded
        }

        ms.Seek(0, SeekOrigin.Begin);
        return Assembly.Load(ms.ToArray());
    }

    // 1. ADV-027: CustomValidator<T> Validation Enforcement

    [Fact]
    public void ADV027_StringPrimitive_CustomValidator_RejectsInvalidInput_OnTryCreate_AndThrowsOnCreate()
    {
        var userCode = @"
using System;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;

namespace AdvTests.CustomValidators;

public sealed class BlocklistValidator : ICustomValidator<string>
{
    public static PrimitiveError Validate(string value)
    {
        if (value.Contains(""malicious"", StringComparison.OrdinalIgnoreCase))
            return new PrimitiveError(""MALICIOUS_INPUT"", ""Input contains forbidden string."");
        return PrimitiveError.None;
    }
}

[StringPrimitive]
[CustomValidator<BlocklistValidator>]
public readonly partial record struct FilteredString;

public static class FilteredStringRunner
{
    public static (bool success, bool isDefault, string errorCode) TryCreate(string input)
    {
        var ok = FilteredString.TryCreate(input, out var res, out var err);
        return (ok, res.IsDefault, err.Code ?? string.Empty);
    }

    public static (bool threw, string exType, string errorCode, string message, string createdVal) Create(string input)
    {
        try
        {
            var result = FilteredString.Create(input);
            return (false, string.Empty, string.Empty, string.Empty, result.Value);
        }
        catch (DomainPrimitiveValidationException ex)
        {
            return (true, ex.GetType().Name, ex.Error.Code ?? string.Empty, ex.Message, string.Empty);
        }
    }
}
";
        var asm = CompileWithSourceGenerator(new StringPrimitiveGenerator(), userCode);
        var runner = asm.GetType("AdvTests.CustomValidators.FilteredStringRunner")!;
        var tryCreate = runner.GetMethod("TryCreate")!;
        var create = runner.GetMethod("Create")!;

        // 1. Adversarial input rejected by TryCreate
        var (okFail, isDefaultFail, codeFail) = ((bool, bool, string))tryCreate.Invoke(null, new object[] { "this is malicious_unvalidated_input" })!;
        okFail.Should().BeFalse();
        isDefaultFail.Should().BeTrue();
        codeFail.Should().Be("MALICIOUS_INPUT");

        // 2. Adversarial input throws DomainPrimitiveValidationException on Create
        var (threwFail, exTypeFail, errCodeFail, _, _) = ((bool, string, string, string, string))create.Invoke(null, new object[] { "this is malicious_unvalidated_input" })!;
        threwFail.Should().BeTrue();
        exTypeFail.Should().Be("DomainPrimitiveValidationException");
        errCodeFail.Should().Be("MALICIOUS_INPUT");

        // 3. Valid input accepted by both TryCreate and Create
        var (okPass, isDefaultPass, codePass) = ((bool, bool, string))tryCreate.Invoke(null, new object[] { "safe input" })!;
        okPass.Should().BeTrue();
        isDefaultPass.Should().BeFalse();
        codePass.Should().BeEmpty();

        var (threwPass, _, _, _, createdVal) = ((bool, string, string, string, string))create.Invoke(null, new object[] { "safe input" })!;
        threwPass.Should().BeFalse();
        createdVal.Should().Be("safe input");
    }

    [Fact]
    public void ADV027_NumericPrimitive_CustomValidator_RejectsInvalidInput_OnTryCreate_AndThrowsOnCreate()
    {
        var userCode = @"
using System;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;

namespace AdvTests.CustomValidators;

public sealed class DivisibleByThreeValidator : ICustomValidator<int>
{
    public static PrimitiveError Validate(int value)
    {
        if (value % 3 != 0)
            return new PrimitiveError(""NOT_DIVISIBLE_BY_3"", ""Value must be divisible by 3."");
        return PrimitiveError.None;
    }
}

[NumericPrimitive<int>]
[CustomValidator<DivisibleByThreeValidator>]
public readonly partial record struct MultipleOfThree;

public static class MultipleOfThreeRunner
{
    public static (bool success, bool isDefault, string errorCode) TryCreate(int input)
    {
        var ok = MultipleOfThree.TryCreate(input, out var res, out var err);
        return (ok, res.IsDefault, err.Code ?? string.Empty);
    }

    public static (bool threw, string exType, string errorCode, int createdVal) Create(int input)
    {
        try
        {
            var res = MultipleOfThree.Create(input);
            return (false, string.Empty, string.Empty, res.Value);
        }
        catch (DomainPrimitiveValidationException ex)
        {
            return (true, ex.GetType().Name, ex.Error.Code ?? string.Empty, 0);
        }
    }
}
";
        var asm = CompileWithSourceGenerator(new NumericPrimitiveGenerator(), userCode);
        var runner = asm.GetType("AdvTests.CustomValidators.MultipleOfThreeRunner")!;
        var tryCreate = runner.GetMethod("TryCreate")!;
        var create = runner.GetMethod("Create")!;

        // 1. Invalid input: 7 is not divisible by 3
        var (okFail, isDefaultFail, codeFail) = ((bool, bool, string))tryCreate.Invoke(null, new object[] { 7 })!;
        okFail.Should().BeFalse();
        isDefaultFail.Should().BeTrue();
        codeFail.Should().Be("NOT_DIVISIBLE_BY_3");

        var (threwFail, exTypeFail, codeFailCreate, _) = ((bool, string, string, int))create.Invoke(null, new object[] { 7 })!;
        threwFail.Should().BeTrue();
        exTypeFail.Should().Be("DomainPrimitiveValidationException");
        codeFailCreate.Should().Be("NOT_DIVISIBLE_BY_3");

        // 2. Valid input: 9 is divisible by 3
        var (okPass, isDefaultPass, _) = ((bool, bool, string))tryCreate.Invoke(null, new object[] { 9 })!;
        okPass.Should().BeTrue();
        isDefaultPass.Should().BeFalse();

        var (threwPass, _, _, valPass) = ((bool, string, string, int))create.Invoke(null, new object[] { 9 })!;
        threwPass.Should().BeFalse();
        valPass.Should().Be(9);
    }

    [Fact]
    public void ADV027_DatePrimitive_CustomValidator_RejectsInvalidInput_OnTryCreate_AndThrowsOnCreate()
    {
        var userCode = @"
using System;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;

namespace AdvTests.CustomValidators;

public sealed class FirstDayOfMonthValidator : ICustomValidator<DateOnly>
{
    public static PrimitiveError Validate(DateOnly value)
    {
        if (value.Day != 1)
            return new PrimitiveError(""FIRST_DAY_REQUIRED"", ""Date must be the first day of the month."");
        return PrimitiveError.None;
    }
}

[DatePrimitive]
[CustomValidator<FirstDayOfMonthValidator>]
public readonly partial record struct MonthFirstDay;

public static class MonthFirstDayRunner
{
    public static (bool success, bool isDefault, string errorCode) TryCreate(DateOnly input)
    {
        var ok = MonthFirstDay.TryCreate(input, out var res, out var err);
        return (ok, res.IsDefault, err.Code ?? string.Empty);
    }

    public static (bool threw, string exType, string errorCode, DateOnly createdVal) Create(DateOnly input)
    {
        try
        {
            var res = MonthFirstDay.Create(input);
            return (false, string.Empty, string.Empty, res.Value);
        }
        catch (DomainPrimitiveValidationException ex)
        {
            return (true, ex.GetType().Name, ex.Error.Code ?? string.Empty, default);
        }
    }
}
";
        var asm = CompileWithSourceGenerator(new DatePrimitiveGenerator(), userCode);
        var runner = asm.GetType("AdvTests.CustomValidators.MonthFirstDayRunner")!;
        var tryCreate = runner.GetMethod("TryCreate")!;
        var create = runner.GetMethod("Create")!;

        // 1. Invalid input: 2026-11-15 (day 15 != 1)
        var invalidDate = new DateOnly(2026, 11, 15);
        var (okFail, isDefaultFail, codeFail) = ((bool, bool, string))tryCreate.Invoke(null, new object[] { invalidDate })!;
        okFail.Should().BeFalse();
        isDefaultFail.Should().BeTrue();
        codeFail.Should().Be("FIRST_DAY_REQUIRED");

        var (threwFail, exTypeFail, codeFailCreate, _) = ((bool, string, string, DateOnly))create.Invoke(null, new object[] { invalidDate })!;
        threwFail.Should().BeTrue();
        exTypeFail.Should().Be("DomainPrimitiveValidationException");
        codeFailCreate.Should().Be("FIRST_DAY_REQUIRED");

        // 2. Valid input: 2026-11-01
        var validDate = new DateOnly(2026, 11, 1);
        var (okPass, isDefaultPass, _) = ((bool, bool, string))tryCreate.Invoke(null, new object[] { validDate })!;
        okPass.Should().BeTrue();
        isDefaultPass.Should().BeFalse();

        var (threwPass, _, _, valPass) = ((bool, string, string, DateOnly))create.Invoke(null, new object[] { validDate })!;
        threwPass.Should().BeFalse();
        valPass.Should().Be(validDate);
    }

    // 2. ADV-028: Normalize<T> Pipeline Execution

    [Fact]
    public void ADV028_StringPrimitive_Normalize_TransformsInput_PriorToValidation()
    {
        var userCode = @"
using System.Text.RegularExpressions;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;

namespace AdvTests.Normalizers;

public sealed class StripPunctuationNormalizer : INormalizer<string>
{
    public static string Normalize(string value) => Regex.Replace(value, @""[^\w]"", """");
}

[StringPrimitive]
[Normalize<StripPunctuationNormalizer>]
[ExactLength(10)]
public readonly partial record struct AccountReference;

public static class AccountReferenceRunner
{
    public static (bool success, string value, string errorCode) TryCreate(string input)
    {
        var ok = AccountReference.TryCreate(input, out var res, out var err);
        return (ok, ok ? res.Value : string.Empty, err.Code ?? string.Empty);
    }

    public static string Create(string input)
    {
        return AccountReference.Create(input).Value;
    }
}
";
        var asm = CompileWithSourceGenerator(new StringPrimitiveGenerator(), userCode);
        var runner = asm.GetType("AdvTests.Normalizers.AccountReferenceRunner")!;
        var tryCreate = runner.GetMethod("TryCreate")!;
        var create = runner.GetMethod("Create")!;

        // Input contains spaces, hyphens, and brackets: length = 14.
        // If normalization ran BEFORE validation, '[ACC-1234-567]' becomes 'ACC1234567' (exact length 10).
        // If normalization was a no-op, validation for ExactLength(10) would fail.
        var rawInput = "[ACC-1234-567]";
        var (ok, value, _) = ((bool, string, string))tryCreate.Invoke(null, new object[] { rawInput })!;
        ok.Should().BeTrue();
        value.Should().Be("ACC1234567");

        var createdVal = (string)create.Invoke(null, new object[] { rawInput })!;
        createdVal.Should().Be("ACC1234567");
    }

    [Fact]
    public void ADV028_StringPrimitive_CustomNormalizer_ChainedWithBuiltInNormalization()
    {
        var userCode = @"
using EricksonLopez.DomainPrimitives;

namespace AdvTests.Normalizers;

public sealed class PrefixNormalizer : INormalizer<string>
{
    public static string Normalize(string value) => ""ID_"" + value;
}

[StringPrimitive]
[Normalize<PrefixNormalizer>]
[Trim]
[UpperCase]
public readonly partial record struct PrefixedId;

public static class PrefixedIdRunner
{
    public static string Create(string input) => PrefixedId.Create(input).Value;
}
";
        var asm = CompileWithSourceGenerator(new StringPrimitiveGenerator(), userCode);
        var runner = asm.GetType("AdvTests.Normalizers.PrefixedIdRunner")!;
        var create = runner.GetMethod("Create")!;

        // Custom normalizer prefixes ID_, then UpperCase makes it uppercase
        var result = (string)create.Invoke(null, new object[] { "  xyz123  " })!;
        result.Should().Be("ID_  XYZ123");
    }

    // =========================================================================
    // 3. Checksums: IBAN mod-97, ISBN-10/13, VIN pos-9
    // =========================================================================

    [Fact]
    public void Checksum_IBAN_Mod97_RejectsInvalidCheckDigits_WithChecksumError()
    {
        var userCode = @"
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;

namespace AdvTests.Checksums;

[IBAN]
public readonly partial record struct BankIban;

public static class IbanRunner
{
    public static (bool success, bool isDefault, string errorCode) TryCreate(string iban)
    {
        var ok = BankIban.TryCreate(iban, out var res, out var err);
        return (ok, res.IsDefault, err.Code ?? string.Empty);
    }

    public static (bool threw, string exType, string errorCode, string message) Create(string iban)
    {
        try
        {
            BankIban.Create(iban);
            return (false, string.Empty, string.Empty, string.Empty);
        }
        catch (DomainPrimitiveValidationException ex)
        {
            return (true, ex.GetType().Name, ex.Error.Code ?? string.Empty, ex.Error.Message);
        }
    }
}
";
        var asm = CompileWithSourceGenerator(new StringPrimitiveGenerator(), userCode);
        var runner = asm.GetType("AdvTests.Checksums.IbanRunner")!;
        var tryCreate = runner.GetMethod("TryCreate")!;
        var create = runner.GetMethod("Create")!;

        // 1. Valid IBAN (GB82WEST12345698765432)
        var (validOk, validDefault, _) = ((bool, bool, string))tryCreate.Invoke(null, new object[] { "GB82WEST12345698765432" })!;
        validOk.Should().BeTrue();
        validDefault.Should().BeFalse();

        // 2. Invalid check digits (GB00WEST12345698765432)
        var (invalidOk, invalidDefault, invalidCode) = ((bool, bool, string))tryCreate.Invoke(null, new object[] { "GB00WEST12345698765432" })!;
        invalidOk.Should().BeFalse();
        invalidDefault.Should().BeTrue();
        invalidCode.Should().Be("CHECKSUM");

        // 3. Create throws DomainPrimitiveValidationException with CHECKSUM code
        var (threw, exType, errCode, errMsg) = ((bool, string, string, string))create.Invoke(null, new object[] { "GB00WEST12345698765432" })!;
        threw.Should().BeTrue();
        exType.Should().Be("DomainPrimitiveValidationException");
        errCode.Should().Be("CHECKSUM");
        errMsg.Should().Contain("mod-97");
    }

    [Fact]
    public void Checksum_ISBN_Attribute_RegexNonBacktrackingSafe_ValidatesChecksum()
    {
        // REMEDIATED:
        // StringPrimitiveGenerator.cs replaces lookahead regex with NonBacktracking-compatible pattern.
        // BookIsbnAttributed compiles and runs cleanly with RegexOptions.NonBacktracking,
        // without throwing TypeInitializationException or NotSupportedException.
        var userCode = @"
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;

namespace AdvTests.Checksums;

[ISBN]
public readonly partial record struct BookIsbnAttributed;

public static class AttributedIsbnRunner
{
    public static (bool success, bool isDefault, string errorCode) TryCreate(string value)
    {
        var ok = BookIsbnAttributed.TryCreate(value, out var result, out var err);
        return (ok, result.IsDefault, err.Code ?? string.Empty);
    }

    public static (bool threw, string exType, string errorCode) Create(string value)
    {
        try
        {
            BookIsbnAttributed.Create(value);
            return (false, string.Empty, string.Empty);
        }
        catch (DomainPrimitiveValidationException ex)
        {
            return (true, ex.GetType().Name, ex.Error.Code ?? string.Empty);
        }
    }
}
";
        var asm = CompileWithSourceGenerator(new StringPrimitiveGenerator(), userCode);
        var runner = asm.GetType("AdvTests.Checksums.AttributedIsbnRunner")!;
        var tryCreate = runner.GetMethod("TryCreate")!;
        var create = runner.GetMethod("Create")!;

        // 1. Valid ISBN-10 unhyphenated
        var (ok10, isDefault10, _) = ((bool, bool, string))tryCreate.Invoke(null, new object[] { "0471958697" })!;
        ok10.Should().BeTrue();
        isDefault10.Should().BeFalse();
        var (threw10, _, _) = ((bool, string, string))create.Invoke(null, new object[] { "0471958697" })!;
        threw10.Should().BeFalse();

        // 2. Valid ISBN-10 hyphenated
        var (ok10Hyphen, isDefault10Hyphen, _) = ((bool, bool, string))tryCreate.Invoke(null, new object[] { "0-306-40615-2" })!;
        ok10Hyphen.Should().BeTrue();
        isDefault10Hyphen.Should().BeFalse();
        var (threw10Hyphen, _, _) = ((bool, string, string))create.Invoke(null, new object[] { "0-306-40615-2" })!;
        threw10Hyphen.Should().BeFalse();

        // 3. Valid ISBN-10 with ISBN prefix (unhyphenated and hyphenated)
        var (ok10Pre1, isDefault10Pre1, _) = ((bool, bool, string))tryCreate.Invoke(null, new object[] { "ISBN 0471958697" })!;
        ok10Pre1.Should().BeTrue();
        isDefault10Pre1.Should().BeFalse();
        var (ok10Pre2, isDefault10Pre2, _) = ((bool, bool, string))tryCreate.Invoke(null, new object[] { "ISBN 0-306-40615-2" })!;
        ok10Pre2.Should().BeTrue();
        isDefault10Pre2.Should().BeFalse();

        // 4. Valid ISBN-10 with check digit X
        var (ok10X, isDefault10X, _) = ((bool, bool, string))tryCreate.Invoke(null, new object[] { "080442957X" })!;
        ok10X.Should().BeTrue();
        isDefault10X.Should().BeFalse();

        // 5. Valid ISBN-13 unhyphenated
        var (ok13Unhyphen, isDefault13Unhyphen, _) = ((bool, bool, string))tryCreate.Invoke(null, new object[] { "9780306406157" })!;
        ok13Unhyphen.Should().BeTrue();
        isDefault13Unhyphen.Should().BeFalse();
        var (threw13Unhyphen, _, _) = ((bool, string, string))create.Invoke(null, new object[] { "9780306406157" })!;
        threw13Unhyphen.Should().BeFalse();

        // 6. Valid ISBN-13 hyphenated
        var (ok13Hyphen, isDefault13Hyphen, _) = ((bool, bool, string))tryCreate.Invoke(null, new object[] { "978-0-306-40615-7" })!;
        ok13Hyphen.Should().BeTrue();
        isDefault13Hyphen.Should().BeFalse();
        var (threw13Hyphen, _, _) = ((bool, string, string))create.Invoke(null, new object[] { "978-0-306-40615-7" })!;
        threw13Hyphen.Should().BeFalse();

        // 7. Valid ISBN-13 with ISBN prefix (unhyphenated and hyphenated)
        var (ok13PreUnhyphen, isDefault13PreUnhyphen, _) = ((bool, bool, string))tryCreate.Invoke(null, new object[] { "ISBN 9780306406157" })!;
        ok13PreUnhyphen.Should().BeTrue();
        isDefault13PreUnhyphen.Should().BeFalse();
        var (okPrefix, isDefaultPrefix, _) = ((bool, bool, string))tryCreate.Invoke(null, new object[] { "ISBN 978-0-306-40615-7" })!;
        okPrefix.Should().BeTrue();
        isDefaultPrefix.Should().BeFalse();

        // 8. Invalid check digits -> CHECKSUM on TryCreate and throw on Create
        var (bad10Ok, _, bad10Code) = ((bool, bool, string))tryCreate.Invoke(null, new object[] { "0471958698" })!;
        bad10Ok.Should().BeFalse();
        bad10Code.Should().Be("CHECKSUM");
        var (bad10Threw, bad10Ex, bad10ExCode) = ((bool, string, string))create.Invoke(null, new object[] { "0471958698" })!;
        bad10Threw.Should().BeTrue();
        bad10Ex.Should().Be("DomainPrimitiveValidationException");
        bad10ExCode.Should().Be("CHECKSUM");

        var (bad13Ok, _, bad13Code) = ((bool, bool, string))tryCreate.Invoke(null, new object[] { "978-0-306-40615-8" })!;
        bad13Ok.Should().BeFalse();
        bad13Code.Should().Be("CHECKSUM");
        var (bad13Threw, bad13Ex, bad13ExCode) = ((bool, string, string))create.Invoke(null, new object[] { "978-0-306-40615-8" })!;
        bad13Threw.Should().BeTrue();
        bad13Ex.Should().Be("DomainPrimitiveValidationException");
        bad13ExCode.Should().Be("CHECKSUM");

        var (bad13UnhyphenOk, _, bad13UnhyphenCode) = ((bool, bool, string))tryCreate.Invoke(null, new object[] { "9780306406158" })!;
        bad13UnhyphenOk.Should().BeFalse();
        bad13UnhyphenCode.Should().Be("CHECKSUM");

        // 9. Invalid formats -> FORMAT on TryCreate
        var (badFormatOk, _, badFormatCode) = ((bool, bool, string))tryCreate.Invoke(null, new object[] { "invalid-isbn" })!;
        badFormatOk.Should().BeFalse();
        badFormatCode.Should().Be("FORMAT");

        var (tooShortOk, _, tooShortCode) = ((bool, bool, string))tryCreate.Invoke(null, new object[] { "12345" })!;
        tooShortOk.Should().BeFalse();
        tooShortCode.Should().Be("FORMAT");

        var (invalidCharOk, _, invalidCharCode) = ((bool, bool, string))tryCreate.Invoke(null, new object[] { "978-0-306-40615-A" })!;
        invalidCharOk.Should().BeFalse();
        invalidCharCode.Should().Be("FORMAT");
    }

    [Fact]
    public void Checksum_ISBN_Algorithm_ValidAndInvalidCheckDigits_WhenLookaheadRegexBypassed()
    {
        // Tests the ISO ISBN checksum algorithm itself when generated without the crashing lookahead regex
        var info = new StringPrimitiveTypeInfo(
            Namespace: "AdvTests.Checksums",
            TypeName: "DirectBookIsbn",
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
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;

namespace AdvTests.Checksums;

public readonly partial record struct DirectBookIsbn;

public static class DirectIsbnRunner
{
    public static (bool success, bool isDefault, string errorCode) TryCreate(string isbn)
    {
        var ok = DirectBookIsbn.TryCreate(isbn, out var res, out var err);
        return (ok, res.IsDefault, err.Code ?? string.Empty);
    }

    public static (bool threw, string exType, string errorCode) Create(string isbn)
    {
        try
        {
            DirectBookIsbn.Create(isbn);
            return (false, string.Empty, string.Empty);
        }
        catch (DomainPrimitiveValidationException ex)
        {
            return (true, ex.GetType().Name, ex.Error.Code ?? string.Empty);
        }
    }
}
";
        var asm = CompileAndLoadAssembly(generatedCode, userCode);
        var runner = asm.GetType("AdvTests.Checksums.DirectIsbnRunner")!;
        var tryCreate = runner.GetMethod("TryCreate")!;
        var create = runner.GetMethod("Create")!;

        // 1. Valid ISBN-10 (0471958697)
        var (ok10, _, _) = ((bool, bool, string))tryCreate.Invoke(null, new object[] { "0471958697" })!;
        ok10.Should().BeTrue();

        // 2. Invalid ISBN-10 check digit (0471958698)
        var (bad10Ok, bad10Default, bad10Code) = ((bool, bool, string))tryCreate.Invoke(null, new object[] { "0471958698" })!;
        bad10Ok.Should().BeFalse();
        bad10Default.Should().BeTrue();
        bad10Code.Should().Be("CHECKSUM");

        // 3. Valid ISBN-13 (9780306406157)
        var (ok13, _, _) = ((bool, bool, string))tryCreate.Invoke(null, new object[] { "9780306406157" })!;
        ok13.Should().BeTrue();

        // 4. Invalid ISBN-13 check digit (9780306406158)
        var (bad13Ok, bad13Default, bad13Code) = ((bool, bool, string))tryCreate.Invoke(null, new object[] { "9780306406158" })!;
        bad13Ok.Should().BeFalse();
        bad13Default.Should().BeTrue();
        bad13Code.Should().Be("CHECKSUM");

        // 5. Create throws on invalid ISBN
        var (threw, exType, errCode) = ((bool, string, string))create.Invoke(null, new object[] { "9780306406158" })!;
        threw.Should().BeTrue();
        exType.Should().Be("DomainPrimitiveValidationException");
        errCode.Should().Be("CHECKSUM");
    }

    [Fact]
    public void Checksum_VIN_RejectsPosition9Mismatch_WithChecksumError()
    {
        var userCode = @"
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;

namespace AdvTests.Checksums;

[VIN]
public readonly partial record struct VehicleVin;

public static class VinRunner
{
    public static (bool success, bool isDefault, string errorCode) TryCreate(string vin)
    {
        var ok = VehicleVin.TryCreate(vin, out var res, out var err);
        return (ok, res.IsDefault, err.Code ?? string.Empty);
    }

    public static (bool threw, string exType, string errorCode, string message) Create(string vin)
    {
        try
        {
            VehicleVin.Create(vin);
            return (false, string.Empty, string.Empty, string.Empty);
        }
        catch (DomainPrimitiveValidationException ex)
        {
            return (true, ex.GetType().Name, ex.Error.Code ?? string.Empty, ex.Error.Message);
        }
    }
}
";
        var asm = CompileWithSourceGenerator(new StringPrimitiveGenerator(), userCode);
        var runner = asm.GetType("AdvTests.Checksums.VinRunner")!;
        var tryCreate = runner.GetMethod("TryCreate")!;
        var create = runner.GetMethod("Create")!;

        // 1. Valid VIN (11111111111111111) check digit at pos 9 (index 8) is '1'
        var (validOk, validDefault, _) = ((bool, bool, string))tryCreate.Invoke(null, new object[] { "11111111111111111" })!;
        validOk.Should().BeTrue();
        validDefault.Should().BeFalse();

        // 2. Corrupt check digit at pos 9: replace '1' with '2' (11111111211111111)
        var (badOk, badDefault, badCode) = ((bool, bool, string))tryCreate.Invoke(null, new object[] { "11111111211111111" })!;
        badOk.Should().BeFalse();
        badDefault.Should().BeTrue();
        badCode.Should().Be("CHECKSUM");

        // 3. Create throws on invalid VIN
        var (threw, exType, errCode, errMsg) = ((bool, string, string, string))create.Invoke(null, new object[] { "11111111211111111" })!;
        threw.Should().BeTrue();
        exType.Should().Be("DomainPrimitiveValidationException");
        errCode.Should().Be("CHECKSUM");
        errMsg.Should().Contain("position-9");
    }

    // =========================================================================
    // 4. ADV-031: CountryCode, LanguageCode, CurrencyCode Alpha Invariant
    // =========================================================================

    [Fact]
    public void ADV031_CountryCode_RejectsNonAlphabeticCharacters()
    {
        var userCode = @"
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;

namespace AdvTests.Shortcuts;

[CountryCode]
public readonly partial record struct IsoCountryCode;

public static class CountryCodeRunner
{
    public static (bool success, string value, string errorCode) TryCreate(string input)
    {
        var ok = IsoCountryCode.TryCreate(input, out var res, out var err);
        return (ok, ok ? res.Value : string.Empty, err.Code ?? string.Empty);
    }

    public static (bool threw, string exType, string errorCode) Create(string input)
    {
        try
        {
            IsoCountryCode.Create(input);
            return (false, string.Empty, string.Empty);
        }
        catch (DomainPrimitiveValidationException ex)
        {
            return (true, ex.GetType().Name, ex.Error.Code ?? string.Empty);
        }
    }
}
";
        var asm = CompileWithSourceGenerator(new StringPrimitiveGenerator(), userCode);
        var runner = asm.GetType("AdvTests.Shortcuts.CountryCodeRunner")!;
        var tryCreate = runner.GetMethod("TryCreate")!;
        var create = runner.GetMethod("Create")!;

        // 1. Digits '99' rejected
        var (dOk, _, dCode) = ((bool, string, string))tryCreate.Invoke(null, new object[] { "99" })!;
        dOk.Should().BeFalse();
        dCode.Should().Be("FORMAT");

        // 2. Symbols '$$' rejected
        var (sOk, _, sCode) = ((bool, string, string))tryCreate.Invoke(null, new object[] { "$$" })!;
        sOk.Should().BeFalse();
        sCode.Should().Be("FORMAT");

        // 3. Mixed 'U1' rejected
        var (mOk, _, mCode) = ((bool, string, string))tryCreate.Invoke(null, new object[] { "U1" })!;
        mOk.Should().BeFalse();
        mCode.Should().Be("FORMAT");

        // 4. Create throws on non-alphabetic input
        var (threw, exType, errCode) = ((bool, string, string))create.Invoke(null, new object[] { "99" })!;
        threw.Should().BeTrue();
        exType.Should().Be("DomainPrimitiveValidationException");
        errCode.Should().Be("FORMAT");

        // 5. Valid alphabetic code 'US' accepted (and lowercase 'us' normalized to uppercase)
        var (vOk, vVal, _) = ((bool, string, string))tryCreate.Invoke(null, new object[] { "us" })!;
        vOk.Should().BeTrue();
        vVal.Should().Be("US");
    }

    [Fact]
    public void ADV031_LanguageCode_RejectsNonAlphabeticCharacters()
    {
        var userCode = @"
using EricksonLopez.DomainPrimitives;

namespace AdvTests.Shortcuts;

[LanguageCode]
public readonly partial record struct IsoLanguageCode;

public static class LanguageCodeRunner
{
    public static (bool success, string value, string errorCode) TryCreate(string input)
    {
        var ok = IsoLanguageCode.TryCreate(input, out var res, out var err);
        return (ok, ok ? res.Value : string.Empty, err.Code ?? string.Empty);
    }
}
";
        var asm = CompileWithSourceGenerator(new StringPrimitiveGenerator(), userCode);
        var runner = asm.GetType("AdvTests.Shortcuts.LanguageCodeRunner")!;
        var tryCreate = runner.GetMethod("TryCreate")!;

        // 1. Digits '12' rejected
        var (dOk, _, dCode) = ((bool, string, string))tryCreate.Invoke(null, new object[] { "12" })!;
        dOk.Should().BeFalse();
        dCode.Should().Be("FORMAT");

        // 2. Symbols '--' rejected
        var (sOk, _, sCode) = ((bool, string, string))tryCreate.Invoke(null, new object[] { "--" })!;
        sOk.Should().BeFalse();
        sCode.Should().Be("FORMAT");

        // 3. Valid lowercase 'en' accepted
        var (vOk, vVal, _) = ((bool, string, string))tryCreate.Invoke(null, new object[] { "en" })!;
        vOk.Should().BeTrue();
        vVal.Should().Be("en");

        // 4. Uppercase 'EN' normalized to lowercase 'en'
        var (uOk, uVal, _) = ((bool, string, string))tryCreate.Invoke(null, new object[] { "EN" })!;
        uOk.Should().BeTrue();
        uVal.Should().Be("en");
    }

    [Fact]
    public void ADV031_CurrencyCode_RejectsNonAlphabeticCharacters()
    {
        var userCode = @"
using EricksonLopez.DomainPrimitives;

namespace AdvTests.Shortcuts;

[CurrencyCode]
public readonly partial record struct IsoCurrencyCode;

public static class CurrencyCodeRunner
{
    public static (bool success, string value, string errorCode) TryCreate(string input)
    {
        var ok = IsoCurrencyCode.TryCreate(input, out var res, out var err);
        return (ok, ok ? res.Value : string.Empty, err.Code ?? string.Empty);
    }
}
";
        var asm = CompileWithSourceGenerator(new StringPrimitiveGenerator(), userCode);
        var runner = asm.GetType("AdvTests.Shortcuts.CurrencyCodeRunner")!;
        var tryCreate = runner.GetMethod("TryCreate")!;

        // 1. Digits '123' rejected
        var (dOk, _, dCode) = ((bool, string, string))tryCreate.Invoke(null, new object[] { "123" })!;
        dOk.Should().BeFalse();
        dCode.Should().Be("FORMAT");

        // 2. Symbols 'U$D' rejected
        var (sOk, _, sCode) = ((bool, string, string))tryCreate.Invoke(null, new object[] { "U$D" })!;
        sOk.Should().BeFalse();
        sCode.Should().Be("FORMAT");

        // 3. Valid alphabetic 'USD' accepted (and lowercase 'usd' normalized to 'USD')
        var (vOk, vVal, _) = ((bool, string, string))tryCreate.Invoke(null, new object[] { "usd" })!;
        vOk.Should().BeTrue();
        vVal.Should().Be("USD");
    }

    // =========================================================================
    // 5. REM-012: TryCreate(null!) Null Safety Contract
    // =========================================================================

    [Fact]
    public void REM012_StringPrimitive_TryCreate_NullInput_ReturnsFalse_WithNullInput_WithoutThrowing()
    {
        var userCode = @"
using System;
using EricksonLopez.DomainPrimitives;

namespace AdvTests.NullSafety;

[StringPrimitive]
[MinLength(1)]
public readonly partial record struct SafeUsername;

public static class SafeUsernameRunner
{
    public static (bool success, bool isDefault, string errorCode) TryCreateNull()
    {
        string? nullStr = null;
        var ok = SafeUsername.TryCreate(nullStr!, out var res, out var err);
        return (ok, res.IsDefault, err.Code ?? string.Empty);
    }

    public static (bool threw, string exType) CreateNull()
    {
        try
        {
            SafeUsername.Create(null!);
            return (false, string.Empty);
        }
        catch (ArgumentNullException ex)
        {
            return (true, ex.GetType().Name);
        }
    }
}
";
        var asm = CompileWithSourceGenerator(new StringPrimitiveGenerator(), userCode);
        var runner = asm.GetType("AdvTests.NullSafety.SafeUsernameRunner")!;
        var tryCreateNull = runner.GetMethod("TryCreateNull")!;
        var createNull = runner.GetMethod("CreateNull")!;

        // 1. TryCreate(null!) must NOT throw NullReferenceException or ArgumentNullException
        var (ok, isDefault, errorCode) = ((bool, bool, string))tryCreateNull.Invoke(null, null)!;
        ok.Should().BeFalse();
        isDefault.Should().BeTrue();
        errorCode.Should().Be("NULL_INPUT");

        // 2. Create(null!) must throw ArgumentNullException
        var (threw, exType) = ((bool, string))createNull.Invoke(null, null)!;
        threw.Should().BeTrue();
        exType.Should().Be("ArgumentNullException");
    }

    [Fact]
    public void REM012_DomainShortcuts_TryCreate_NullInput_ReturnsNullInputError_AcrossShortcuts()
    {
        var userCode = @"
using EricksonLopez.DomainPrimitives;

namespace AdvTests.NullSafety;

[CountryCode]
public readonly partial record struct NullCheckCountry;

[IBAN]
public readonly partial record struct NullCheckIban;

public static class ShortcutNullRunner
{
    public static (bool countryOk, string countryCode, bool ibanOk, string ibanCode) TestNulls()
    {
        var cOk = NullCheckCountry.TryCreate(null!, out _, out var cErr);
        var iOk = NullCheckIban.TryCreate(null!, out _, out var iErr);
        return (cOk, cErr.Code ?? string.Empty, iOk, iErr.Code ?? string.Empty);
    }
}
";
        var asm = CompileWithSourceGenerator(new StringPrimitiveGenerator(), userCode);
        var runner = asm.GetType("AdvTests.NullSafety.ShortcutNullRunner")!;
        var testNulls = runner.GetMethod("TestNulls")!;

        var (cOk, cCode, iOk, iCode) = ((bool, string, bool, string))testNulls.Invoke(null, null)!;
        cOk.Should().BeFalse();
        cCode.Should().Be("NULL_INPUT");
        iOk.Should().BeFalse();
        iCode.Should().Be("NULL_INPUT");
    }

    // =========================================================================
    // 6. Adversarial Stress Harness: ISBN and Stacked CustomValidators
    // =========================================================================

    [Fact]
    public void Adversarial_ISBN_HostileStressMatrix_EmpiricalVerification()
    {
        var userCode = @"
using System;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;

namespace AdvTests.HostileStress;

[ISBN]
public readonly partial record struct HostileIsbn;

public static class HostileIsbnRunner
{
    public static (bool success, string code) TryCreate(string? value)
    {
        var ok = HostileIsbn.TryCreate(value!, out _, out var err);
        return (ok, err.Code ?? string.Empty);
    }

    public static (bool threw, string exType, string code) Create(string? value)
    {
        try
        {
            HostileIsbn.Create(value!);
            return (false, string.Empty, string.Empty);
        }
        catch (DomainPrimitiveValidationException ex)
        {
            return (true, ex.GetType().Name, ex.Error.Code ?? string.Empty);
        }
        catch (ArgumentNullException ex)
        {
            return (true, ex.GetType().Name, ""ARG_NULL"");
        }
    }
}
";
        var asm = CompileWithSourceGenerator(new StringPrimitiveGenerator(), userCode);
        var runner = asm.GetType("AdvTests.HostileStress.HostileIsbnRunner")!;
        var tryCreate = runner.GetMethod("TryCreate")!;
        var create = runner.GetMethod("Create")!;

        // --- 1. Valid ISBN Matrix (10 & 13, hyphenated, unhyphenated, prefixed, X check digit) ---
        string[] validInputs = new[]
        {
            "0471958697",                  // ISBN-10 unhyphenated
            "0-306-40615-2",                // ISBN-10 hyphenated
            "ISBN 0471958697",              // ISBN-10 prefixed unhyphenated
            "ISBN 0-306-40615-2",            // ISBN-10 prefixed hyphenated
            "ISBN-10 0-306-40615-2",         // ISBN-10 with ISBN-10 prefix
            "ISBN-10: 0-306-40615-2",        // ISBN-10 with ISBN-10: prefix
            "080442957X",                  // ISBN-10 with uppercase X
            "0-8044-2957-x",                // ISBN-10 with lowercase x
            "9780306406157",                // ISBN-13 unhyphenated
            "978-0-306-40615-7",            // ISBN-13 hyphenated
            "ISBN 9780306406157",            // ISBN-13 prefixed unhyphenated
            "ISBN 978-0-306-40615-7",        // ISBN-13 prefixed hyphenated
            "ISBN-13: 978-0-306-40615-7",    // ISBN-13 with ISBN-13: prefix
            "  978-0-306-40615-7  "          // Leading/trailing whitespace (trimmed)
        };

        foreach (var valid in validInputs)
        {
            var (ok, code) = ((bool, string))tryCreate.Invoke(null, new object[] { valid })!;
            ok.Should().BeTrue($"Expected '{valid}' to be valid ISBN but got error code '{code}'");

            var (threw, exType, _) = ((bool, string, string))create.Invoke(null, new object[] { valid })!;
            threw.Should().BeFalse($"Expected '{valid}' to create without exception, but threw {exType}");
        }

        // --- 2. Invalid Checksum Matrix (must fail with CHECKSUM and throw) ---
        string[] badChecksumInputs = new[]
        {
            "0471958698",                  // ISBN-10 check digit mismatch (8 != 7)
            "0-306-40615-9",                // ISBN-10 hyphenated mismatch (9 != 2)
            "0-8044-2957-9",                // ISBN-10 (expected X, got 9)
            "9780306406158",                // ISBN-13 unhyphenated mismatch (8 != 7)
            "978-0-306-40615-8",            // ISBN-13 hyphenated mismatch (8 != 7)
            "ISBN 978-0-306-40615-8",        // ISBN-13 prefixed mismatch
            "ISBN-13: 978-0-306-40615-8"     // ISBN-13 prefixed mismatch
        };

        foreach (var bad in badChecksumInputs)
        {
            var (ok, code) = ((bool, string))tryCreate.Invoke(null, new object[] { bad })!;
            ok.Should().BeFalse($"Expected '{bad}' to fail checksum");
            code.Should().Be("CHECKSUM", $"Expected '{bad}' to have CHECKSUM error code");

            var (threw, exType, exCode) = ((bool, string, string))create.Invoke(null, new object[] { bad })!;
            threw.Should().BeTrue($"Expected '{bad}' to throw on Create");
            exType.Should().Be("DomainPrimitiveValidationException");
            exCode.Should().Be("CHECKSUM");
        }

        // --- 3. Format Violation Matrix (must fail with FORMAT on TryCreate) ---
        string[] badFormatInputs = new[]
        {
            "invalid-isbn",
            "123456789",                  // 9 digits (too short)
            "12345678901",                // 11 digits (invalid length)
            "978030640615",               // 12 digits (too short for 13)
            "97803064061578",             // 14 digits (too long)
            "0-306-40615-A",              // Invalid letter in ISBN-10
            "978-0-306-40615-X",          // X is not valid check digit for ISBN-13
            "ISBN ",                      // Only prefix
            "ISBN-10 "                    // Only prefix
        };

        foreach (var bad in badFormatInputs)
        {
            var (ok, code) = ((bool, string))tryCreate.Invoke(null, new object[] { bad })!;
            ok.Should().BeFalse($"Expected format violation for '{bad}'");
            code.Should().Be("FORMAT", $"Expected FORMAT error code for '{bad}'");
        }

        // --- 4. Null Safety Guard ---
        var (nullOk, nullCode) = ((bool, string))tryCreate.Invoke(null, new object?[] { null })!;
        nullOk.Should().BeFalse();
        nullCode.Should().Be("NULL_INPUT");

        var (nullThrew, nullExType, _) = ((bool, string, string))create.Invoke(null, new object?[] { null })!;
        nullThrew.Should().BeTrue();
        nullExType.Should().Be("ArgumentNullException");
    }

    [Fact]
    public void Adversarial_StackedCustomValidators_ThreeLevelStackingAndShortCircuit()
    {
        var stringInfo = new StringPrimitiveTypeInfo(
            Namespace: "AdvTests.Stacked",
            TypeName: "TripleCustomString",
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
                "global::AdvTests.Stacked.StringValOne",
                "global::AdvTests.Stacked.StringValTwo",
                "global::AdvTests.Stacked.StringValThree"
            )),
            Normalizers: new EquatableArray<string>(ImmutableArray<string>.Empty)
        );

        var generatedCode = StringPrimitiveGenerator.GenerateStringPrimitive(stringInfo);
        var userCode = @"
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;

namespace AdvTests.Stacked;

public sealed class StringValOne : ICustomValidator<string>
{
    public static PrimitiveError Validate(string value) =>
        value.StartsWith(""["") ? PrimitiveError.None : new PrimitiveError(""MUST_START_BRACKET"", ""Must start with ["");
}

public sealed class StringValTwo : ICustomValidator<string>
{
    public static PrimitiveError Validate(string value) =>
        value.EndsWith(""]"") ? PrimitiveError.None : new PrimitiveError(""MUST_END_BRACKET"", ""Must end with ]"");
}

public sealed class StringValThree : ICustomValidator<string>
{
    public static PrimitiveError Validate(string value) =>
        value.Contains(""forbidden"") ? new PrimitiveError(""FORBIDDEN"", ""Contains forbidden"") : PrimitiveError.None;
}

public readonly partial record struct TripleCustomString;

public static class TripleRunner
{
    public static (bool success, string code) TryCreate(string input)
    {
        var ok = TripleCustomString.TryCreate(input, out _, out var err);
        return (ok, err.Code ?? string.Empty);
    }
}
";

        var asm = CompileAndLoadAssembly(generatedCode, userCode);
        var runner = asm.GetType("AdvTests.Stacked.TripleRunner")!;
        var tryCreate = runner.GetMethod("TryCreate")!;

        // 1. All three pass
        var (okAll, _) = ((bool, string))tryCreate.Invoke(null, new object[] { "[valid text]" })!;
        okAll.Should().BeTrue();

        // 2. Fails validator 1
        var (fail1Ok, fail1Code) = ((bool, string))tryCreate.Invoke(null, new object[] { "valid text]" })!;
        fail1Ok.Should().BeFalse();
        fail1Code.Should().Be("MUST_START_BRACKET");

        // 3. Passes 1, fails validator 2
        var (fail2Ok, fail2Code) = ((bool, string))tryCreate.Invoke(null, new object[] { "[valid text" })!;
        fail2Ok.Should().BeFalse();
        fail2Code.Should().Be("MUST_END_BRACKET");

        // 4. Passes 1 & 2, fails validator 3
        var (fail3Ok, fail3Code) = ((bool, string))tryCreate.Invoke(null, new object[] { "[forbidden text]" })!;
        fail3Ok.Should().BeFalse();
        fail3Code.Should().Be("FORBIDDEN");
    }
}

