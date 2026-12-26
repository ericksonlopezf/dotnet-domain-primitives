// Copyright © Erickson Lopez. MIT License.
#pragma warning disable CA1052, CA1861, CA2201, CA1822, CS8602, CS8604
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using AwesomeAssertions;
using EricksonLopez.DomainPrimitives.Generators;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace EricksonLopez.DomainPrimitives.SourceGenerators.Tests;

/// <summary>
/// Empirical adversarial challenge tests for Milestone 3 Iteration 2:
/// 1. ISBN boundary cases:
///    - ISBN-10 check digit 'X' and 'x' (e.g. valid "080442957X", "0-8044-2957-x")
///    - ISBN-13 beginning with 978 vs 979
///    - Spaces, hyphens, and whitespace combinations
///    - Rejection of invalid characters, formats, and lengths
/// 2. Stacked custom validators:
///    - 3 or more stacked custom validators on String, Numeric, and Date primitives
///    - Verification that all validators execute sequentially and short-circuit on the first error
/// </summary>
public class EmpiricalChallengerM3Iteration2Tests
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
            "AdvM3Iter2Assembly_" + Guid.NewGuid().ToString("N"),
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
            var errors = string.Join("\n", emitResult.Diagnostics
                .Where(d => d.Severity == DiagnosticSeverity.Error)
                .Select(d => $"{d.Id}: {d.GetMessage()} at {d.Location}"));
            throw new InvalidOperationException($"Compilation failed with errors:\n{errors}");
        }

        try
        {
            Assembly.LoadFrom(GetAbstractionsDllPath());
        }
        catch
        {
            // Already loaded
        }

        ms.Seek(0, SeekOrigin.Begin);
        return Assembly.Load(ms.ToArray());
    }

    // 1. ISBN Boundary Cases

    [Fact]
    public void ISBN_BoundaryTesting_CheckDigitX_And_x_Accepted()
    {
        var userCode = @"
using EricksonLopez.DomainPrimitives;

namespace AdvM3Iter2.Isbn;

[ISBN]
public readonly partial record struct BookIsbn;

public static class IsbnRunner
{
    public static (bool success, string code) TryCreate(string? value)
    {
        var ok = BookIsbn.TryCreate(value, out _, out var err);
        return (ok, err.Code ?? string.Empty);
    }
}
";
        var asm = CompileWithSourceGenerator(new StringPrimitiveGenerator(), userCode);
        var runner = asm.GetType("AdvM3Iter2.Isbn.IsbnRunner")!;
        var tryCreate = runner.GetMethod("TryCreate")!;

        // 1. ISBN-10 check digit 'X' uppercase (valid: "080442957X")
        var (okUpperX, codeUpperX) = ((bool, string))tryCreate.Invoke(null, new object?[] { "080442957X" })!;
        okUpperX.Should().BeTrue($"'080442957X' should be valid, but got code '{codeUpperX}'");

        // 2. ISBN-10 check digit 'x' lowercase (valid: "080442957x")
        var (okLowerX, codeLowerX) = ((bool, string))tryCreate.Invoke(null, new object?[] { "080442957x" })!;
        okLowerX.Should().BeTrue($"'080442957x' should be valid, but got code '{codeLowerX}'");

        // 3. ISBN-10 with hyphens and 'X': "0-8044-2957-X"
        var (okHyphenUpper, codeHyphenUpper) = ((bool, string))tryCreate.Invoke(null, new object?[] { "0-8044-2957-X" })!;
        okHyphenUpper.Should().BeTrue($"'0-8044-2957-X' should be valid, but got code '{codeHyphenUpper}'");

        // 4. ISBN-10 with hyphens and 'x': "0-8044-2957-x"
        var (okHyphenLower, codeHyphenLower) = ((bool, string))tryCreate.Invoke(null, new object?[] { "0-8044-2957-x" })!;
        okHyphenLower.Should().BeTrue($"'0-8044-2957-x' should be valid, but got code '{codeHyphenLower}'");

        // 5. ISBN-10 with spaces and 'X': "0 8044 2957 X"
        var (okSpaceUpper, codeSpaceUpper) = ((bool, string))tryCreate.Invoke(null, new object?[] { "0 8044 2957 X" })!;
        okSpaceUpper.Should().BeTrue($"'0 8044 2957 X' should be valid, but got code '{codeSpaceUpper}'");

        // 6. ISBN-10 with spaces and 'x': "0 8044 2957 x"
        var (okSpaceLower, codeSpaceLower) = ((bool, string))tryCreate.Invoke(null, new object?[] { "0 8044 2957 x" })!;
        okSpaceLower.Should().BeTrue($"'0 8044 2957 x' should be valid, but got code '{codeSpaceLower}'");
    }

    [Fact]
    public void ISBN_BoundaryTesting_Isbn13_BeginningWith978_And_979_Accepted_OtherPrefixesRejected()
    {
        var userCode = @"
using EricksonLopez.DomainPrimitives;

namespace AdvM3Iter2.Isbn;

[ISBN]
public readonly partial record struct BookIsbn;

public static class IsbnRunner
{
    public static (bool success, string code) TryCreate(string? value)
    {
        var ok = BookIsbn.TryCreate(value, out _, out var err);
        return (ok, err.Code ?? string.Empty);
    }
}
";
        var asm = CompileWithSourceGenerator(new StringPrimitiveGenerator(), userCode);
        var runner = asm.GetType("AdvM3Iter2.Isbn.IsbnRunner")!;
        var tryCreate = runner.GetMethod("TryCreate")!;

        // 1. Valid ISBN-13 beginning with 978 with hyphens ("978-0-306-40615-7")
        var (ok978Hyphen, code978Hyphen) = ((bool, string))tryCreate.Invoke(null, new object?[] { "978-0-306-40615-7" })!;
        ok978Hyphen.Should().BeTrue($"978 ISBN-13 with hyphens should be valid, but got '{code978Hyphen}'");

        // 2. Valid ISBN-13 beginning with 978 without hyphens ("9780306406157")
        var (ok978Raw, code978Raw) = ((bool, string))tryCreate.Invoke(null, new object?[] { "9780306406157" })!;
        ok978Raw.Should().BeTrue($"978 ISBN-13 raw should be valid, but got '{code978Raw}'");

        // 3. Valid ISBN-13 beginning with 979 with hyphens ("979-8-123-45678-1")
        var (ok979Hyphen, code979Hyphen) = ((bool, string))tryCreate.Invoke(null, new object?[] { "979-8-123-45678-1" })!;
        ok979Hyphen.Should().BeTrue($"979 ISBN-13 with hyphens should be valid, but got '{code979Hyphen}'");

        // 4. Valid ISBN-13 beginning with 979 without hyphens ("9798123456781")
        var (ok979Raw, code979Raw) = ((bool, string))tryCreate.Invoke(null, new object?[] { "9798123456781" })!;
        ok979Raw.Should().BeTrue($"979 ISBN-13 raw should be valid, but got '{code979Raw}'");

        // 5. 13-digit number beginning with 977 (ISSN prefix, not ISBN) must be rejected with FORMAT
        var (ok977, code977) = ((bool, string))tryCreate.Invoke(null, new object?[] { "977-1-234-56789-0" })!;
        ok977.Should().BeFalse();
        code977.Should().Be("FORMAT");

        // 6. 13-digit number beginning with 976 must be rejected with FORMAT
        var (ok976, code976) = ((bool, string))tryCreate.Invoke(null, new object?[] { "976-1-234-56789-0" })!;
        ok976.Should().BeFalse();
        code976.Should().Be("FORMAT");

        // 7. 13-digit number beginning with 980 must be rejected with FORMAT
        var (ok980, code980) = ((bool, string))tryCreate.Invoke(null, new object?[] { "980-1-234-56789-0" })!;
        ok980.Should().BeFalse();
        code980.Should().Be("FORMAT");
    }

    [Fact]
    public void ISBN_BoundaryTesting_SpacesHyphensAndPrefixes_AcceptedAndRejectedCorrectly()
    {
        var userCode = @"
using EricksonLopez.DomainPrimitives;

namespace AdvM3Iter2.Isbn;

[ISBN]
public readonly partial record struct BookIsbn;

public static class IsbnRunner
{
    public static (bool success, string code) TryCreate(string? value)
    {
        var ok = BookIsbn.TryCreate(value, out _, out var err);
        return (ok, err.Code ?? string.Empty);
    }
}
";
        var asm = CompileWithSourceGenerator(new StringPrimitiveGenerator(), userCode);
        var runner = asm.GetType("AdvM3Iter2.Isbn.IsbnRunner")!;
        var tryCreate = runner.GetMethod("TryCreate")!;

        // 1. Leading and trailing whitespace should be trimmed and accepted
        var (okTrim, codeTrim) = ((bool, string))tryCreate.Invoke(null, new object?[] { "   080442957X   " })!;
        okTrim.Should().BeTrue($"Whitespace-padded ISBN should be trimmed and accepted, but got '{codeTrim}'");

        // 2. Prefixes: "ISBN 978-0-306-40615-7"
        var (okPref1, codePref1) = ((bool, string))tryCreate.Invoke(null, new object?[] { "ISBN 978-0-306-40615-7" })!;
        okPref1.Should().BeTrue($"'ISBN 978-0-306-40615-7' should be valid, but got '{codePref1}'");

        // 3. Prefixes: "ISBN-10 0-8044-2957-X"
        var (okPref2, codePref2) = ((bool, string))tryCreate.Invoke(null, new object?[] { "ISBN-10 0-8044-2957-X" })!;
        okPref2.Should().BeTrue($"'ISBN-10 0-8044-2957-X' should be valid, but got '{codePref2}'");

        // 4. Prefixes: "ISBN-13 979-8-123-45678-1"
        var (okPref3, codePref3) = ((bool, string))tryCreate.Invoke(null, new object?[] { "ISBN-13 979-8-123-45678-1" })!;
        okPref3.Should().BeTrue($"'ISBN-13 979-8-123-45678-1' should be valid, but got '{codePref3}'");

        // 5. Prefixes with colon: "ISBN: 978-0-306-40615-7"
        var (okPref4, codePref4) = ((bool, string))tryCreate.Invoke(null, new object?[] { "ISBN: 978-0-306-40615-7" })!;
        okPref4.Should().BeTrue($"'ISBN: 978-0-306-40615-7' should be valid, but got '{codePref4}'");

        // 6. Prefixes with colon: "ISBN-10: 080442957X"
        var (okPref5, codePref5) = ((bool, string))tryCreate.Invoke(null, new object?[] { "ISBN-10: 080442957X" })!;
        okPref5.Should().BeTrue($"'ISBN-10: 080442957X' should be valid, but got '{codePref5}'");

        // 7. Consecutive hyphens must be rejected with FORMAT: "0--8044-2957-X"
        var (okConsecutive, codeConsecutive) = ((bool, string))tryCreate.Invoke(null, new object?[] { "0--8044-2957-X" })!;
        okConsecutive.Should().BeFalse();
        codeConsecutive.Should().Be("FORMAT");

        // 8. Leading hyphen must be rejected with FORMAT: "-08044-2957-X"
        var (okLeadingHyphen, codeLeadingHyphen) = ((bool, string))tryCreate.Invoke(null, new object?[] { "-08044-2957-X" })!;
        okLeadingHyphen.Should().BeFalse();
        codeLeadingHyphen.Should().Be("FORMAT");

        // 9. Trailing hyphen must be rejected with FORMAT: "0-8044-2957-X-"
        var (okTrailingHyphen, codeTrailingHyphen) = ((bool, string))tryCreate.Invoke(null, new object?[] { "0-8044-2957-X-" })!;
        okTrailingHyphen.Should().BeFalse();
        codeTrailingHyphen.Should().Be("FORMAT");
    }

    [Fact]
    public void ISBN_BoundaryTesting_RejectionOfInvalidCharactersAndLengths()
    {
        var userCode = @"
using EricksonLopez.DomainPrimitives;

namespace AdvM3Iter2.Isbn;

[ISBN]
public readonly partial record struct BookIsbn;

public static class IsbnRunner
{
    public static (bool success, string code) TryCreate(string? value)
    {
        var ok = BookIsbn.TryCreate(value, out _, out var err);
        return (ok, err.Code ?? string.Empty);
    }
}
";
        var asm = CompileWithSourceGenerator(new StringPrimitiveGenerator(), userCode);
        var runner = asm.GetType("AdvM3Iter2.Isbn.IsbnRunner")!;
        var tryCreate = runner.GetMethod("TryCreate")!;

        // 1. Invalid checksum for ISBN-10 ("0804429570" instead of 'X')
        var (bad10Ok, bad10Code) = ((bool, string))tryCreate.Invoke(null, new object?[] { "0804429570" })!;
        bad10Ok.Should().BeFalse();
        bad10Code.Should().Be("CHECKSUM");

        // 2. Invalid checksum for ISBN-13 ("978-0-306-40615-8" instead of 7)
        var (bad13Ok, bad13Code) = ((bool, string))tryCreate.Invoke(null, new object?[] { "978-0-306-40615-8" })!;
        bad13Ok.Should().BeFalse();
        bad13Code.Should().Be("CHECKSUM");

        // 3. ISBN-13 ending with 'X' is invalid (ISBN-13 check digit must be numeric 0-9)
        var (bad13XOk, bad13XCode) = ((bool, string))tryCreate.Invoke(null, new object?[] { "978-0-306-40615-X" })!;
        bad13XOk.Should().BeFalse();
        bad13XCode.Should().Be("FORMAT");

        // 4. 'X' in the middle of ISBN-10 is invalid
        var (midXOk, midXCode) = ((bool, string))tryCreate.Invoke(null, new object?[] { "0804X29570" })!;
        midXOk.Should().BeFalse();
        midXCode.Should().Be("FORMAT");

        // 5. Non-digit/non-X characters
        var (charAOk, charACode) = ((bool, string))tryCreate.Invoke(null, new object?[] { "080442957A" })!;
        charAOk.Should().BeFalse();
        charACode.Should().Be("FORMAT");

        var (symbolOk, symbolCode) = ((bool, string))tryCreate.Invoke(null, new object?[] { "080442957?" })!;
        symbolOk.Should().BeFalse();
        symbolCode.Should().Be("FORMAT");

        // 6. Invalid length: 9 digits
        var (len9Ok, len9Code) = ((bool, string))tryCreate.Invoke(null, new object?[] { "080442957" })!;
        len9Ok.Should().BeFalse();
        len9Code.Should().Be("FORMAT");

        // 7. Invalid length: 11 digits
        var (len11Ok, len11Code) = ((bool, string))tryCreate.Invoke(null, new object?[] { "08044295701" })!;
        len11Ok.Should().BeFalse();
        len11Code.Should().Be("FORMAT");

        // 8. Invalid length: 12 digits
        var (len12Ok, len12Code) = ((bool, string))tryCreate.Invoke(null, new object?[] { "978030640615" })!;
        len12Ok.Should().BeFalse();
        len12Code.Should().Be("FORMAT");

        // 9. Invalid length: 14 digits
        var (len14Ok, len14Code) = ((bool, string))tryCreate.Invoke(null, new object?[] { "97803064061571" })!;
        len14Ok.Should().BeFalse();
        len14Code.Should().Be("FORMAT");

        // 10. Empty string
        var (emptyOk, emptyCode) = ((bool, string))tryCreate.Invoke(null, new object?[] { "" })!;
        emptyOk.Should().BeFalse();
        emptyCode.Should().Be("EMPTY");

        // 11. Whitespace only string
        var (wsOk, wsCode) = ((bool, string))tryCreate.Invoke(null, new object?[] { "   " })!;
        wsOk.Should().BeFalse();
        wsCode.Should().Be("EMPTY");

        // 12. Null string
        var (nullOk, nullCode) = ((bool, string))tryCreate.Invoke(null, new object?[] { null })!;
        nullOk.Should().BeFalse();
        nullCode.Should().Be("NULL_INPUT");
    }

    // 2. Stacked Custom Validators: String Primitive (4 validators)

    [Fact]
    public void StackedCustomValidators_StringPrimitive_4Validators_SequentialExecutionAndShortCircuit()
    {
        var userCode = @"
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;

namespace AdvM3Iter2.StackedString;

public sealed class Validator1 : ICustomValidator<string>
{
    public static int CallCount = 0;
    public static PrimitiveError Validate(string value)
    {
        CallCount++;
        if (value.Contains(""err1""))
            return new PrimitiveError(""ERR_1"", ""Failed validator 1."");
        return PrimitiveError.None;
    }
}

public sealed class Validator2 : ICustomValidator<string>
{
    public static int CallCount = 0;
    public static PrimitiveError Validate(string value)
    {
        CallCount++;
        if (value.Contains(""err2""))
            return new PrimitiveError(""ERR_2"", ""Failed validator 2."");
        return PrimitiveError.None;
    }
}

public sealed class Validator3 : ICustomValidator<string>
{
    public static int CallCount = 0;
    public static PrimitiveError Validate(string value)
    {
        CallCount++;
        if (value.Contains(""err3""))
            return new PrimitiveError(""ERR_3"", ""Failed validator 3."");
        return PrimitiveError.None;
    }
}

public sealed class Validator4 : ICustomValidator<string>
{
    public static int CallCount = 0;
    public static PrimitiveError Validate(string value)
    {
        CallCount++;
        if (value.Contains(""err4""))
            return new PrimitiveError(""ERR_4"", ""Failed validator 4."");
        return PrimitiveError.None;
    }
}

[StringPrimitive]
[CustomValidator<Validator1>]
[CustomValidator<Validator2>]
[CustomValidator<Validator3>]
[CustomValidator<Validator4>]
public readonly partial record struct StackedStringPrimitive;

public static class StackedStringRunner
{
    public static void ResetCounts()
    {
        Validator1.CallCount = 0;
        Validator2.CallCount = 0;
        Validator3.CallCount = 0;
        Validator4.CallCount = 0;
    }

    public static (int c1, int c2, int c3, int c4) GetCounts()
    {
        return (Validator1.CallCount, Validator2.CallCount, Validator3.CallCount, Validator4.CallCount);
    }

    public static (bool success, string code) TryCreate(string value)
    {
        var ok = StackedStringPrimitive.TryCreate(value, out _, out var err);
        return (ok, err.Code ?? string.Empty);
    }
}
";
        var asm = CompileWithSourceGenerator(new StringPrimitiveGenerator(), userCode);
        var runner = asm.GetType("AdvM3Iter2.StackedString.StackedStringRunner")!;
        var resetCounts = runner.GetMethod("ResetCounts")!;
        var getCounts = runner.GetMethod("GetCounts")!;
        var tryCreate = runner.GetMethod("TryCreate")!;

        // 1. Clean input: all 4 validators execute and pass
        resetCounts.Invoke(null, null);
        var (okClean, codeClean) = ((bool, string))tryCreate.Invoke(null, new object[] { "clean input" })!;
        okClean.Should().BeTrue();
        codeClean.Should().BeEmpty();
        var countsClean = ((int, int, int, int))getCounts.Invoke(null, null)!;
        countsClean.Should().Be((1, 1, 1, 1), "All 4 validators should execute when input is clean");

        // 2. Input triggers Validator 1, 2, 3, 4: MUST short-circuit at Validator 1
        resetCounts.Invoke(null, null);
        var (ok1234, code1234) = ((bool, string))tryCreate.Invoke(null, new object[] { "test_err1_err2_err3_err4" })!;
        ok1234.Should().BeFalse();
        code1234.Should().Be("ERR_1");
        var counts1234 = ((int, int, int, int))getCounts.Invoke(null, null)!;
        counts1234.Should().Be((1, 0, 0, 0), "Must short-circuit immediately after validator 1 fails");

        // 3. Input triggers Validator 2, 3, 4: MUST short-circuit at Validator 2
        resetCounts.Invoke(null, null);
        var (ok234, code234) = ((bool, string))tryCreate.Invoke(null, new object[] { "test_err2_err3_err4" })!;
        ok234.Should().BeFalse();
        code234.Should().Be("ERR_2");
        var counts234 = ((int, int, int, int))getCounts.Invoke(null, null)!;
        counts234.Should().Be((1, 1, 0, 0), "Validator 1 passes, validator 2 fails, short-circuit 3 and 4");

        // 4. Input triggers Validator 3, 4: MUST short-circuit at Validator 3
        resetCounts.Invoke(null, null);
        var (ok34, code34) = ((bool, string))tryCreate.Invoke(null, new object[] { "test_err3_err4" })!;
        ok34.Should().BeFalse();
        code34.Should().Be("ERR_3");
        var counts34 = ((int, int, int, int))getCounts.Invoke(null, null)!;
        counts34.Should().Be((1, 1, 1, 0), "Validator 1 and 2 pass, validator 3 fails, short-circuit 4");

        // 5. Input triggers Validator 4: MUST execute all 4 and fail on Validator 4
        resetCounts.Invoke(null, null);
        var (ok4, code4) = ((bool, string))tryCreate.Invoke(null, new object[] { "test_err4" })!;
        ok4.Should().BeFalse();
        code4.Should().Be("ERR_4");
        var counts4 = ((int, int, int, int))getCounts.Invoke(null, null)!;
        counts4.Should().Be((1, 1, 1, 1), "Validators 1, 2, 3 pass, validator 4 fails");
    }

    // 3. Stacked Custom Validators: Numeric Primitive (3 validators)

    [Fact]
    public void StackedCustomValidators_NumericPrimitive_3Validators_SequentialExecutionAndShortCircuit()
    {
        var userCode = @"
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;

namespace AdvM3Iter2.StackedNumeric;

public sealed class NonNegativeValidator : ICustomValidator<int>
{
    public static int CallCount = 0;
    public static PrimitiveError Validate(int value)
    {
        CallCount++;
        if (value < 0)
            return new PrimitiveError(""ERR_NEGATIVE"", ""Value cannot be negative."");
        return PrimitiveError.None;
    }
}

public sealed class EvenValidator : ICustomValidator<int>
{
    public static int CallCount = 0;
    public static PrimitiveError Validate(int value)
    {
        CallCount++;
        if (value % 2 != 0)
            return new PrimitiveError(""ERR_ODD"", ""Value must be even."");
        return PrimitiveError.None;
    }
}

public sealed class MaxLimitValidator : ICustomValidator<int>
{
    public static int CallCount = 0;
    public static PrimitiveError Validate(int value)
    {
        CallCount++;
        if (value > 100)
            return new PrimitiveError(""ERR_MAX"", ""Value cannot exceed 100."");
        return PrimitiveError.None;
    }
}

[NumericPrimitive<int>]
[CustomValidator<NonNegativeValidator>]
[CustomValidator<EvenValidator>]
[CustomValidator<MaxLimitValidator>]
public readonly partial record struct StackedNumericPrimitive;

public static class StackedNumericRunner
{
    public static void ResetCounts()
    {
        NonNegativeValidator.CallCount = 0;
        EvenValidator.CallCount = 0;
        MaxLimitValidator.CallCount = 0;
    }

    public static (int c1, int c2, int c3) GetCounts()
    {
        return (NonNegativeValidator.CallCount, EvenValidator.CallCount, MaxLimitValidator.CallCount);
    }

    public static (bool success, string code) TryCreate(int value)
    {
        var ok = StackedNumericPrimitive.TryCreate(value, out _, out var err);
        return (ok, err.Code ?? string.Empty);
    }
}
";
        var asm = CompileWithSourceGenerator(new NumericPrimitiveGenerator(), userCode);
        var runner = asm.GetType("AdvM3Iter2.StackedNumeric.StackedNumericRunner")!;
        var resetCounts = runner.GetMethod("ResetCounts")!;
        var getCounts = runner.GetMethod("GetCounts")!;
        var tryCreate = runner.GetMethod("TryCreate")!;

        // 1. Valid input (e.g. 50): all 3 validators run and pass
        resetCounts.Invoke(null, null);
        var (ok50, code50) = ((bool, string))tryCreate.Invoke(null, new object[] { 50 })!;
        ok50.Should().BeTrue();
        code50.Should().BeEmpty();
        var counts50 = ((int, int, int))getCounts.Invoke(null, null)!;
        counts50.Should().Be((1, 1, 1), "All 3 validators run on valid input");

        // 2. Negative and odd input (-5): Validator 1 fails, short-circuit 2 and 3
        resetCounts.Invoke(null, null);
        var (okNeg5, codeNeg5) = ((bool, string))tryCreate.Invoke(null, new object[] { -5 })!;
        okNeg5.Should().BeFalse();
        codeNeg5.Should().Be("ERR_NEGATIVE");
        var countsNeg5 = ((int, int, int))getCounts.Invoke(null, null)!;
        countsNeg5.Should().Be((1, 0, 0), "Validator 1 short-circuits validators 2 and 3");

        // 3. Positive and odd input (15): Validator 1 passes, Validator 2 fails, short-circuit 3
        resetCounts.Invoke(null, null);
        var (ok15, code15) = ((bool, string))tryCreate.Invoke(null, new object[] { 15 })!;
        ok15.Should().BeFalse();
        code15.Should().Be("ERR_ODD");
        var counts15 = ((int, int, int))getCounts.Invoke(null, null)!;
        counts15.Should().Be((1, 1, 0), "Validator 2 short-circuits validator 3");

        // 4. Positive, even, but exceeds max (102): Validators 1 and 2 pass, Validator 3 fails
        resetCounts.Invoke(null, null);
        var (ok102, code102) = ((bool, string))tryCreate.Invoke(null, new object[] { 102 })!;
        ok102.Should().BeFalse();
        code102.Should().Be("ERR_MAX");
        var counts102 = ((int, int, int))getCounts.Invoke(null, null)!;
        counts102.Should().Be((1, 1, 1), "All 3 validators executed, 3rd failed");
    }

    // 4. Stacked Custom Validators: Date Primitive (3 validators)

    [Fact]
    public void StackedCustomValidators_DatePrimitive_3Validators_SequentialExecutionAndShortCircuit()
    {
        var userCode = @"
using System;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;

namespace AdvM3Iter2.StackedDate;

public sealed class MinYearValidator : ICustomValidator<DateOnly>
{
    public static int CallCount = 0;
    public static PrimitiveError Validate(DateOnly value)
    {
        CallCount++;
        if (value.Year < 2020)
            return new PrimitiveError(""ERR_MIN_YEAR"", ""Year cannot be earlier than 2020."");
        return PrimitiveError.None;
    }
}

public sealed class NoDecemberValidator : ICustomValidator<DateOnly>
{
    public static int CallCount = 0;
    public static PrimitiveError Validate(DateOnly value)
    {
        CallCount++;
        if (value.Month == 12)
            return new PrimitiveError(""ERR_NO_DECEMBER"", ""Month cannot be December."");
        return PrimitiveError.None;
    }
}

public sealed class NoDay13Validator : ICustomValidator<DateOnly>
{
    public static int CallCount = 0;
    public static PrimitiveError Validate(DateOnly value)
    {
        CallCount++;
        if (value.Day == 13)
            return new PrimitiveError(""ERR_NO_DAY_13"", ""Day cannot be 13."");
        return PrimitiveError.None;
    }
}

[DatePrimitive(Kind = DatePrimitiveKind.DateOnly)]
[CustomValidator<MinYearValidator>]
[CustomValidator<NoDecemberValidator>]
[CustomValidator<NoDay13Validator>]
public readonly partial record struct StackedDatePrimitive;

public static class StackedDateRunner
{
    public static void ResetCounts()
    {
        MinYearValidator.CallCount = 0;
        NoDecemberValidator.CallCount = 0;
        NoDay13Validator.CallCount = 0;
    }

    public static (int c1, int c2, int c3) GetCounts()
    {
        return (MinYearValidator.CallCount, NoDecemberValidator.CallCount, NoDay13Validator.CallCount);
    }

    public static (bool success, string code) TryCreate(DateOnly value)
    {
        var ok = StackedDatePrimitive.TryCreate(value, out _, out var err);
        return (ok, err.Code ?? string.Empty);
    }
}
";
        var asm = CompileWithSourceGenerator(new DatePrimitiveGenerator(), userCode);
        var runner = asm.GetType("AdvM3Iter2.StackedDate.StackedDateRunner")!;
        var resetCounts = runner.GetMethod("ResetCounts")!;
        var getCounts = runner.GetMethod("GetCounts")!;
        var tryCreate = runner.GetMethod("TryCreate")!;

        // 1. Valid date: 2025-06-15 -> all 3 validators run and pass
        resetCounts.Invoke(null, null);
        var (okClean, codeClean) = ((bool, string))tryCreate.Invoke(null, new object[] { new DateOnly(2025, 6, 15) })!;
        okClean.Should().BeTrue();
        codeClean.Should().BeEmpty();
        var countsClean = ((int, int, int))getCounts.Invoke(null, null)!;
        countsClean.Should().Be((1, 1, 1), "All 3 validators run on valid date");

        // 2. Fails validator 1, 2, and 3: 2019-12-13 -> short-circuits at validator 1
        resetCounts.Invoke(null, null);
        var (ok1, code1) = ((bool, string))tryCreate.Invoke(null, new object[] { new DateOnly(2019, 12, 13) })!;
        ok1.Should().BeFalse();
        code1.Should().Be("ERR_MIN_YEAR");
        var counts1 = ((int, int, int))getCounts.Invoke(null, null)!;
        counts1.Should().Be((1, 0, 0), "Validator 1 short-circuits validators 2 and 3");

        // 3. Passes validator 1, fails validator 2 and 3: 2025-12-13 -> short-circuits at validator 2
        resetCounts.Invoke(null, null);
        var (ok2, code2) = ((bool, string))tryCreate.Invoke(null, new object[] { new DateOnly(2025, 12, 13) })!;
        ok2.Should().BeFalse();
        code2.Should().Be("ERR_NO_DECEMBER");
        var counts2 = ((int, int, int))getCounts.Invoke(null, null)!;
        counts2.Should().Be((1, 1, 0), "Validator 2 short-circuits validator 3");

        // 4. Passes validator 1 and 2, fails validator 3: 2025-06-13 -> fails on validator 3
        resetCounts.Invoke(null, null);
        var (ok3, code3) = ((bool, string))tryCreate.Invoke(null, new object[] { new DateOnly(2025, 6, 13) })!;
        ok3.Should().BeFalse();
        code3.Should().Be("ERR_NO_DAY_13");
        var counts3 = ((int, int, int))getCounts.Invoke(null, null)!;
        counts3.Should().Be((1, 1, 1), "Validators 1, 2, and 3 executed, 3rd failed");
    }
}
