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
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace EricksonLopez.DomainPrimitives.SourceGenerators.Tests;

public class EmpiricalChallengerM3Tests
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
            "EmpiricalM3Assembly_" + Guid.NewGuid().ToString("N"),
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

    private static SemanticModel CreateSemanticModel(string source)
    {
        var syntaxTree = CSharpSyntaxTree.ParseText(
            TestCompilationHelper.EnsureUsings(source),
            new CSharpParseOptions(LanguageVersion.CSharp11));
        var references = GetNet10References();
        var compilation = CSharpCompilation.Create(
            "SemanticAssembly_" + Guid.NewGuid().ToString("N"),
            new[] { syntaxTree },
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var errors = compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToArray();
        if (errors.Length > 0)
        {
            throw new InvalidOperationException("CreateSemanticModel failed:\n" + string.Join("\n", errors.Select(e => e.ToString())));
        }

        return compilation.GetSemanticModel(syntaxTree);
    }

    // 1. ADV-029: Price Verification

    [Fact]
    public void ADV029_Price_ExtractTypeInfo_And_RejectsNegativeValues_AcceptsZeroAndPositive()
    {
        var source = @"
using EricksonLopez.DomainPrimitives;

namespace ChallengerNamespace
{
    [Price]
    public readonly partial record struct ChallengerPrice;
}";
        var model = CreateSemanticModel(source);
        var syntax = model.SyntaxTree.GetRoot().DescendantNodes().OfType<RecordDeclarationSyntax>().First();
        var info = NumericPrimitiveGenerator.ExtractTypeInfo(model, syntax, default);

        info.Should().NotBeNull();
        info!.BackingTypeName.Should().Be("decimal");
        info.DomainShortcut.Should().Be("Price");
        info.RangeMin.Should().Be(0);
        info.RangeMax.Should().Be(double.MaxValue);
        info.AllowAddition.Should().BeTrue();
        info.AllowSubtraction.Should().BeTrue();

        var generatedCode = NumericPrimitiveGenerator.GenerateNumericPrimitive(info);
        var userCode = @"
using System;
using EricksonLopez.DomainPrimitives.Validation;

namespace ChallengerNamespace;

public readonly partial record struct ChallengerPrice;

public static class PriceRunner
{
    public static (bool success, string code, string message) TryCreate(decimal value)
    {
        var ok = ChallengerPrice.TryCreate(value, out _, out var err);
        return (ok, err.Code ?? string.Empty, err.Message ?? string.Empty);
    }

    public static Type GetBackingType()
    {
        return typeof(ChallengerPrice).GetProperty(""Value"")!.PropertyType;
    }

    public static void Create(decimal value)
    {
        ChallengerPrice.Create(value);
    }
}
";
        var asm = CompileAndLoadAssembly(generatedCode, userCode);
        var runner = asm.GetType("ChallengerNamespace.PriceRunner")!;

        var backingType = (Type)runner.GetMethod("GetBackingType")!.Invoke(null, null)!;
        backingType.FullName.Should().Be("System.Decimal");

        var tryCreate = runner.GetMethod("TryCreate")!;

        // Negative values: must be rejected with RANGE
        var (okNeg999, codeNeg999, msgNeg999) = ((bool, string, string))tryCreate.Invoke(null, new object[] { -999.99m })!;
        okNeg999.Should().BeFalse();
        codeNeg999.Should().Be("RANGE");
        msgNeg999.Should().Contain("ChallengerPrice must be at least 0");

        var (okNegSmall, codeNegSmall, _) = ((bool, string, string))tryCreate.Invoke(null, new object[] { -0.01m })!;
        okNegSmall.Should().BeFalse();
        codeNegSmall.Should().Be("RANGE");

        // Zero and positive values: must be accepted
        var (okZero, _, _) = ((bool, string, string))tryCreate.Invoke(null, new object[] { 0.00m })!;
        okZero.Should().BeTrue();

        var (okPos, _, _) = ((bool, string, string))tryCreate.Invoke(null, new object[] { 19.99m })!;
        okPos.Should().BeTrue();

        // Calling Create(-999.99m) must throw DomainPrimitiveValidationException
        var createMethod = runner.GetMethod("Create")!;
        Action act = () =>
        {
            try { createMethod.Invoke(null, new object[] { -999.99m }); }
            catch (TargetInvocationException ex) { throw ex.InnerException!; }
        };
        var thrown = act.Should().Throw<ArgumentException>().Which;
        thrown.GetType().Name.Should().Be("DomainPrimitiveValidationException");
    }

    // 2. ADV-029: TaxRate Verification

    [Fact]
    public void ADV029_TaxRate_ExtractTypeInfo_And_RejectsNegativeAndAbove100_AcceptsInRange()
    {
        var source = @"
using EricksonLopez.DomainPrimitives;

namespace ChallengerNamespace
{
    [TaxRate]
    public readonly partial record struct ChallengerTaxRate;
}";
        var model = CreateSemanticModel(source);
        var syntax = model.SyntaxTree.GetRoot().DescendantNodes().OfType<RecordDeclarationSyntax>().First();
        var info = NumericPrimitiveGenerator.ExtractTypeInfo(model, syntax, default);

        info.Should().NotBeNull();
        info!.BackingTypeName.Should().Be("decimal");
        info.DomainShortcut.Should().Be("TaxRate");
        info.RangeMin.Should().Be(0);
        info.RangeMax.Should().Be(100);

        var generatedCode = NumericPrimitiveGenerator.GenerateNumericPrimitive(info);
        var userCode = @"
using System;
using EricksonLopez.DomainPrimitives.Validation;

namespace ChallengerNamespace;

public readonly partial record struct ChallengerTaxRate;

public static class TaxRateRunner
{
    public static (bool success, string code, string message) TryCreate(decimal value)
    {
        var ok = ChallengerTaxRate.TryCreate(value, out _, out var err);
        return (ok, err.Code ?? string.Empty, err.Message ?? string.Empty);
    }

    public static Type GetBackingType()
    {
        return typeof(ChallengerTaxRate).GetProperty(""Value"")!.PropertyType;
    }

    public static void Create(decimal value)
    {
        ChallengerTaxRate.Create(value);
    }
}
";
        var asm = CompileAndLoadAssembly(generatedCode, userCode);
        var runner = asm.GetType("ChallengerNamespace.TaxRateRunner")!;

        var backingType = (Type)runner.GetMethod("GetBackingType")!.Invoke(null, null)!;
        backingType.FullName.Should().Be("System.Decimal");

        var tryCreate = runner.GetMethod("TryCreate")!;

        // -50m must be rejected
        var (okNeg50, codeNeg50, _) = ((bool, string, string))tryCreate.Invoke(null, new object[] { -50m })!;
        okNeg50.Should().BeFalse();
        codeNeg50.Should().Be("RANGE");

        // 150m must be rejected
        var (ok150, code150, _) = ((bool, string, string))tryCreate.Invoke(null, new object[] { 150m })!;
        ok150.Should().BeFalse();
        code150.Should().Be("RANGE");

        // Boundary tests
        var (okNeg01, codeNeg01, _) = ((bool, string, string))tryCreate.Invoke(null, new object[] { -0.01m })!;
        okNeg01.Should().BeFalse();
        codeNeg01.Should().Be("RANGE");

        var (ok10001, code10001, _) = ((bool, string, string))tryCreate.Invoke(null, new object[] { 100.01m })!;
        ok10001.Should().BeFalse();
        code10001.Should().Be("RANGE");

        // Valid values
        var (ok0, _, _) = ((bool, string, string))tryCreate.Invoke(null, new object[] { 0m })!;
        ok0.Should().BeTrue();

        var (ok50, _, _) = ((bool, string, string))tryCreate.Invoke(null, new object[] { 50m })!;
        ok50.Should().BeTrue();

        var (ok100, _, _) = ((bool, string, string))tryCreate.Invoke(null, new object[] { 100m })!;
        ok100.Should().BeTrue();

        // Create exceptions
        var createMethod = runner.GetMethod("Create")!;
        Action actNeg = () =>
        {
            try { createMethod.Invoke(null, new object[] { -50m }); }
            catch (TargetInvocationException ex) { throw ex.InnerException!; }
        };
        var thrownNeg = actNeg.Should().Throw<ArgumentException>().Which;
        thrownNeg.GetType().Name.Should().Be("DomainPrimitiveValidationException");

        Action act150 = () =>
        {
            try { createMethod.Invoke(null, new object[] { 150m }); }
            catch (TargetInvocationException ex) { throw ex.InnerException!; }
        };
        var thrown150 = act150.Should().Throw<ArgumentException>().Which;
        thrown150.GetType().Name.Should().Be("DomainPrimitiveValidationException");
    }

    // 3. ADV-029: Score Verification

    [Fact]
    public void ADV029_Score_ExtractTypeInfo_BackingTypeIsInt_RejectsOutOfRange_Accepts0And100()
    {
        var source = @"
using EricksonLopez.DomainPrimitives;

namespace ChallengerNamespace
{
    [Score]
    public readonly partial record struct ChallengerScore;
}";
        var model = CreateSemanticModel(source);
        var syntax = model.SyntaxTree.GetRoot().DescendantNodes().OfType<RecordDeclarationSyntax>().First();
        var info = NumericPrimitiveGenerator.ExtractTypeInfo(model, syntax, default);

        info.Should().NotBeNull();
        info!.BackingTypeName.Should().Be("int");
        info.DomainShortcut.Should().Be("Score");
        info.RangeMin.Should().Be(0);
        info.RangeMax.Should().Be(100);

        var generatedCode = NumericPrimitiveGenerator.GenerateNumericPrimitive(info);
        var userCode = @"
using System;
using EricksonLopez.DomainPrimitives.Validation;

namespace ChallengerNamespace;

public readonly partial record struct ChallengerScore;

public static class ScoreRunner
{
    public static (bool success, string code, string message) TryCreate(int value)
    {
        var ok = ChallengerScore.TryCreate(value, out _, out var err);
        return (ok, err.Code ?? string.Empty, err.Message ?? string.Empty);
    }

    public static Type GetBackingType()
    {
        return typeof(ChallengerScore).GetProperty(""Value"")!.PropertyType;
    }

    public static void Create(int value)
    {
        ChallengerScore.Create(value);
    }
}
";
        var asm = CompileAndLoadAssembly(generatedCode, userCode);
        var runner = asm.GetType("ChallengerNamespace.ScoreRunner")!;

        var backingType = (Type)runner.GetMethod("GetBackingType")!.Invoke(null, null)!;
        backingType.FullName.Should().Be("System.Int32");

        var tryCreate = runner.GetMethod("TryCreate")!;

        // -1 must be rejected
        var (okNeg1, codeNeg1, msgNeg1) = ((bool, string, string))tryCreate.Invoke(null, new object[] { -1 })!;
        okNeg1.Should().BeFalse();
        codeNeg1.Should().Be("RANGE");
        msgNeg1.Should().Contain("ChallengerScore must be at least 0");

        // 101 must be rejected
        var (ok101, code101, msg101) = ((bool, string, string))tryCreate.Invoke(null, new object[] { 101 })!;
        ok101.Should().BeFalse();
        code101.Should().Be("RANGE");
        msg101.Should().Contain("ChallengerScore must be at most 100");

        // 0 and 100 accepted
        var (ok0, _, _) = ((bool, string, string))tryCreate.Invoke(null, new object[] { 0 })!;
        ok0.Should().BeTrue();

        var (ok50, _, _) = ((bool, string, string))tryCreate.Invoke(null, new object[] { 50 })!;
        ok50.Should().BeTrue();

        var (ok100, _, _) = ((bool, string, string))tryCreate.Invoke(null, new object[] { 100 })!;
        ok100.Should().BeTrue();

        // Create exceptions
        var createMethod = runner.GetMethod("Create")!;
        Action actNeg = () =>
        {
            try { createMethod.Invoke(null, new object[] { -1 }); }
            catch (TargetInvocationException ex) { throw ex.InnerException!; }
        };
        var thrownNeg = actNeg.Should().Throw<ArgumentException>().Which;
        thrownNeg.GetType().Name.Should().Be("DomainPrimitiveValidationException");

        Action act101 = () =>
        {
            try { createMethod.Invoke(null, new object[] { 101 }); }
            catch (TargetInvocationException ex) { throw ex.InnerException!; }
        };
        var thrown101 = act101.Should().Throw<ArgumentException>().Which;
        thrown101.GetType().Name.Should().Be("DomainPrimitiveValidationException");
    }

    // 4. ADV-029: Quantity Verification

    [Fact]
    public void ADV029_Quantity_ExtractTypeInfo_BackingTypeIsInt_RejectsNegative_Accepts0And100()
    {
        var source = @"
using EricksonLopez.DomainPrimitives;

namespace ChallengerNamespace
{
    [Quantity]
    public readonly partial record struct ChallengerQuantity;
}";
        var model = CreateSemanticModel(source);
        var syntax = model.SyntaxTree.GetRoot().DescendantNodes().OfType<RecordDeclarationSyntax>().First();
        var info = NumericPrimitiveGenerator.ExtractTypeInfo(model, syntax, default);

        info.Should().NotBeNull();
        info!.BackingTypeName.Should().Be("int");
        info.DomainShortcut.Should().Be("Quantity");
        info.RangeMin.Should().Be(0);
        info.RangeMax.Should().Be(int.MaxValue);
        info.AllowAddition.Should().BeTrue();
        info.AllowSubtraction.Should().BeTrue();

        var generatedCode = NumericPrimitiveGenerator.GenerateNumericPrimitive(info);
        var userCode = @"
using System;
using EricksonLopez.DomainPrimitives.Validation;

namespace ChallengerNamespace;

public readonly partial record struct ChallengerQuantity;

public static class QuantityRunner
{
    public static (bool success, string code, string message) TryCreate(int value)
    {
        var ok = ChallengerQuantity.TryCreate(value, out _, out var err);
        return (ok, err.Code ?? string.Empty, err.Message ?? string.Empty);
    }

    public static Type GetBackingType()
    {
        return typeof(ChallengerQuantity).GetProperty(""Value"")!.PropertyType;
    }

    public static void Create(int value)
    {
        ChallengerQuantity.Create(value);
    }
}
";
        var asm = CompileAndLoadAssembly(generatedCode, userCode);
        var runner = asm.GetType("ChallengerNamespace.QuantityRunner")!;

        var backingType = (Type)runner.GetMethod("GetBackingType")!.Invoke(null, null)!;
        backingType.FullName.Should().Be("System.Int32");

        var tryCreate = runner.GetMethod("TryCreate")!;

        // -1 must be rejected
        var (okNeg1, codeNeg1, msgNeg1) = ((bool, string, string))tryCreate.Invoke(null, new object[] { -1 })!;
        okNeg1.Should().BeFalse();
        codeNeg1.Should().Be("RANGE");
        msgNeg1.Should().Contain("ChallengerQuantity must be at least 0");

        // -999 must be rejected
        var (okNeg999, codeNeg999, _) = ((bool, string, string))tryCreate.Invoke(null, new object[] { -999 })!;
        okNeg999.Should().BeFalse();
        codeNeg999.Should().Be("RANGE");

        // 0 and 100 accepted
        var (ok0, _, _) = ((bool, string, string))tryCreate.Invoke(null, new object[] { 0 })!;
        ok0.Should().BeTrue();

        var (ok100, _, _) = ((bool, string, string))tryCreate.Invoke(null, new object[] { 100 })!;
        ok100.Should().BeTrue();

        // Create(-1) throws DomainPrimitiveValidationException
        var createMethod = runner.GetMethod("Create")!;
        Action actNeg = () =>
        {
            try { createMethod.Invoke(null, new object[] { -1 }); }
            catch (TargetInvocationException ex) { throw ex.InnerException!; }
        };
        var thrownNeg = actNeg.Should().Throw<ArgumentException>().Which;
        thrownNeg.GetType().Name.Should().Be("DomainPrimitiveValidationException");
    }

    // 5. ADV-030: BusinessDate Weekend Invariant Verification

    [Fact]
    public void ADV030_BusinessDate_DefaultAllowWeekendsFalse_RejectsSaturdayAndSunday_AcceptsWeekdays()
    {
        var source = @"
using EricksonLopez.DomainPrimitives;

namespace ChallengerNamespace
{
    [BusinessDate]
    public readonly partial record struct ChallengerBusinessDate;
}";
        var model = CreateSemanticModel(source);
        var syntax = model.SyntaxTree.GetRoot().DescendantNodes().OfType<RecordDeclarationSyntax>().First();
        var info = DatePrimitiveGenerator.ExtractTypeInfo(model, syntax, default);

        info.Should().NotBeNull();
        info!.DomainShortcut.Should().Be("BusinessDate");
        info.Kind.Should().Be("DateOnly");
        info.AllowWeekends.Should().BeFalse();

        var generatedCode = DatePrimitiveGenerator.GenerateDatePrimitive(info);
        var userCode = @"
using System;
using EricksonLopez.DomainPrimitives.Validation;

namespace ChallengerNamespace;

public readonly partial record struct ChallengerBusinessDate;

public static class BusinessDateRunner
{
    public static (bool success, string code, string message) TryCreate(DateOnly value)
    {
        var ok = ChallengerBusinessDate.TryCreate(value, out _, out var err);
        return (ok, err.Code ?? string.Empty, err.Message ?? string.Empty);
    }

    public static void Create(DateOnly value)
    {
        ChallengerBusinessDate.Create(value);
    }
}
";
        var asm = CompileAndLoadAssembly(generatedCode, userCode);
        var runner = asm.GetType("ChallengerNamespace.BusinessDateRunner")!;
        var tryCreate = runner.GetMethod("TryCreate")!;

        // 2026-10-31 is Saturday
        var saturday = new DateOnly(2026, 10, 31);
        saturday.DayOfWeek.Should().Be(DayOfWeek.Saturday);
        var (okSat, codeSat, msgSat) = ((bool, string, string))tryCreate.Invoke(null, new object[] { saturday })!;
        okSat.Should().BeFalse();
        codeSat.Should().Be("BUSINESS_DATE");
        msgSat.Should().Contain("cannot fall on a weekend (Saturday or Sunday)");

        // 2026-11-01 is Sunday
        var sunday = new DateOnly(2026, 11, 1);
        sunday.DayOfWeek.Should().Be(DayOfWeek.Sunday);
        var (okSun, codeSun, msgSun) = ((bool, string, string))tryCreate.Invoke(null, new object[] { sunday })!;
        okSun.Should().BeFalse();
        codeSun.Should().Be("BUSINESS_DATE");
        msgSun.Should().Contain("cannot fall on a weekend (Saturday or Sunday)");

        // 2026-10-30 is Friday (Weekday) -> Accepted
        var friday = new DateOnly(2026, 10, 30);
        friday.DayOfWeek.Should().Be(DayOfWeek.Friday);
        var (okFri, _, _) = ((bool, string, string))tryCreate.Invoke(null, new object[] { friday })!;
        okFri.Should().BeTrue();

        // 2026-11-02 is Monday (Weekday) -> Accepted
        var monday = new DateOnly(2026, 11, 2);
        monday.DayOfWeek.Should().Be(DayOfWeek.Monday);
        var (okMon, _, _) = ((bool, string, string))tryCreate.Invoke(null, new object[] { monday })!;
        okMon.Should().BeTrue();

        // Create on Saturday throws DomainPrimitiveValidationException
        var createMethod = runner.GetMethod("Create")!;
        Action actSat = () =>
        {
            try { createMethod.Invoke(null, new object[] { saturday }); }
            catch (TargetInvocationException ex) { throw ex.InnerException!; }
        };
        var thrownSat = actSat.Should().Throw<ArgumentException>().Which;
        thrownSat.GetType().Name.Should().Be("DomainPrimitiveValidationException");
    }

    [Fact]
    public void ADV030_BusinessDate_AllowWeekendsTrue_AcceptsSaturdayAndSunday()
    {
        var source = @"
using EricksonLopez.DomainPrimitives;

namespace ChallengerNamespace
{
    [BusinessDate(AllowWeekends = true)]
    public readonly partial record struct ChallengerWeekendAllowedDate;
}";
        var model = CreateSemanticModel(source);
        var syntax = model.SyntaxTree.GetRoot().DescendantNodes().OfType<RecordDeclarationSyntax>().First();
        var info = DatePrimitiveGenerator.ExtractTypeInfo(model, syntax, default);

        info.Should().NotBeNull();
        info!.DomainShortcut.Should().Be("BusinessDate");
        info.AllowWeekends.Should().BeTrue();

        var generatedCode = DatePrimitiveGenerator.GenerateDatePrimitive(info);
        var userCode = @"
using System;

namespace ChallengerNamespace;

public readonly partial record struct ChallengerWeekendAllowedDate;

public static class WeekendAllowedRunner
{
    public static bool TryCreate(DateOnly value)
    {
        return ChallengerWeekendAllowedDate.TryCreate(value, out _, out _);
    }
}
";
        var asm = CompileAndLoadAssembly(generatedCode, userCode);
        var runner = asm.GetType("ChallengerNamespace.WeekendAllowedRunner")!;
        var tryCreate = runner.GetMethod("TryCreate")!;

        var saturday = new DateOnly(2026, 10, 31);
        var okSat = (bool)tryCreate.Invoke(null, new object[] { saturday })!;
        okSat.Should().BeTrue();

        var sunday = new DateOnly(2026, 11, 1);
        var okSun = (bool)tryCreate.Invoke(null, new object[] { sunday })!;
        okSun.Should().BeTrue();
    }

    // 6. REM-016: Email Length Guard & Regex Precedence Verification

    [Fact]
    public void REM016_Email_AcceptsLength254_RejectsLength255_WithLengthGuardBeforeRegex()
    {
        var source = @"
using EricksonLopez.DomainPrimitives;

namespace ChallengerNamespace
{
    [Email]
    public readonly partial record struct ChallengerEmail;
}";
        var model = CreateSemanticModel(source);
        var syntax = model.SyntaxTree.GetRoot().DescendantNodes().OfType<RecordDeclarationSyntax>().First();
        var info = StringPrimitiveGenerator.ExtractTypeInfo(model, syntax, default);

        info.Should().NotBeNull();
        info!.DomainShortcut.Should().Be("Email");
        info.MaxLength.Should().Be(254);
        info.Trim.Should().BeTrue();
        info.LowerCase.Should().BeTrue();
        info.NotEmpty.Should().BeTrue();

        var generatedCode = StringPrimitiveGenerator.GenerateStringPrimitive(info);

        // Verify generated code structure in TryValidate: Length guard precedes Regex check
        var tryValidateIdx = generatedCode.IndexOf("private static global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError TryValidate(string value)", StringComparison.Ordinal);
        tryValidateIdx.Should().BeGreaterThan(0);

        var lengthCheckIdx = generatedCode.IndexOf("if (value.Length > 254)", tryValidateIdx, StringComparison.Ordinal);
        var regexCheckIdx = generatedCode.IndexOf("ValidationRegex.IsMatch(value)", tryValidateIdx, StringComparison.Ordinal);

        lengthCheckIdx.Should().BeGreaterThan(tryValidateIdx, "Generated code must include Length > 254 guard inside TryValidate");
        regexCheckIdx.Should().BeGreaterThan(lengthCheckIdx, "Length check must appear BEFORE regex execution in TryValidate");

        var userCode = @"
using System;
using EricksonLopez.DomainPrimitives.Validation;

namespace ChallengerNamespace;

public readonly partial record struct ChallengerEmail;

public static class EmailRunner
{
    public static (bool success, string code, string message) TryCreate(string value)
    {
        var ok = ChallengerEmail.TryCreate(value, out _, out var err);
        return (ok, err.Code ?? string.Empty, err.Message ?? string.Empty);
    }

    public static void Create(string value)
    {
        ChallengerEmail.Create(value);
    }
}
";
        var asm = CompileAndLoadAssembly(generatedCode, userCode);
        var runner = asm.GetType("ChallengerNamespace.EmailRunner")!;
        var tryCreate = runner.GetMethod("TryCreate")!;

        // Construct valid 254-character email
        // domain: "@example.com" = 12 characters
        // local part: 242 'a's
        // total: 242 + 12 = 254 characters
        var domain = "@example.com";
        var local242 = new string('a', 254 - domain.Length);
        var email254 = local242 + domain;
        email254.Length.Should().Be(254);

        var (ok254, code254, _) = ((bool, string, string))tryCreate.Invoke(null, new object[] { email254 })!;
        ok254.Should().BeTrue($"A valid 254-character RFC 5321 email must be accepted, but got code '{code254}'");

        // Construct 255-character email with structurally valid email format
        // local part: 243 'a's + "@example.com" = 255 characters
        var local243 = new string('a', 255 - domain.Length);
        var email255 = local243 + domain;
        email255.Length.Should().Be(255);

        var (ok255, code255, msg255) = ((bool, string, string))tryCreate.Invoke(null, new object[] { email255 })!;
        ok255.Should().BeFalse("A 255-character email must be rejected by the RFC 5321 length guard");
        code255.Should().Be("LENGTH", "The length guard must reject before regex; code must be LENGTH (not REGEX or FORMAT)");
        msg255.Should().Contain("must be at most 254 character(s)");

        // Create(email255) throws DomainPrimitiveValidationException
        var createMethod = runner.GetMethod("Create")!;
        Action act255 = () =>
        {
            try { createMethod.Invoke(null, new object[] { email255 }); }
            catch (TargetInvocationException ex) { throw ex.InnerException!; }
        };
        var thrown255 = act255.Should().Throw<ArgumentException>().Which;
        thrown255.GetType().Name.Should().Be("DomainPrimitiveValidationException");
    }
}
