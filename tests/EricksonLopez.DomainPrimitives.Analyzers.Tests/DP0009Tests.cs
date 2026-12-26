// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using EricksonLopez.DomainPrimitives.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

using CSharpAnalyzerTest = EricksonLopez.DomainPrimitives.Analyzers.Tests.Net80AnalyzerTest<EricksonLopez.DomainPrimitives.Analyzers.MissingValidationAnalyzer>;
using CSharpCodeFixTest = EricksonLopez.DomainPrimitives.Analyzers.Tests.Net80CodeFixTest<EricksonLopez.DomainPrimitives.Analyzers.MissingValidationAnalyzer, EricksonLopez.DomainPrimitives.Analyzers.MissingValidationCodeFixProvider>;

namespace EricksonLopez.DomainPrimitives.Analyzers.Tests;

public class DP0009Tests
{
    private const string AttributeCode = RoslynTestSnippets.AllAttributes;

    [Fact]
    public async Task DP0009_PrimitiveWithoutValidation_TriggersDP0009()
    {
        var testCode = @"
using EricksonLopez.DomainPrimitives;

" + AttributeCode + @"
[StringPrimitive]
public readonly partial record struct {|DP0009:UserId|} { }
";

        var test = new CSharpAnalyzerTest
        {
            TestCode = testCode,
        };

        await test.RunAsync();
    }

    [Fact]
    public async Task DP0009_PrimitiveWithValidation_DoesNotTriggerDP0009()
    {
        var testCode = @"
using EricksonLopez.DomainPrimitives.Validation;

" + AttributeCode + @"
[StringPrimitive]
[NotEmpty]
public readonly partial record struct UserId { }
";

        var test = new CSharpAnalyzerTest
        {
            TestCode = testCode,
        };

        await test.RunAsync();
    }

    [Fact]
    public async Task DP0009_NumericPrimitiveWithoutValidation_TriggersDP0009()
    {
        var testCode = @"

" + AttributeCode + @"
[NumericPrimitive<int>]
public readonly partial record struct {|DP0009:UserId|} { }
";

        var test = new CSharpAnalyzerTest
        {
            TestCode = testCode,
        };

        await test.RunAsync();
    }

    [Fact]
    public async Task DP0009_GenericNumericStringWithoutValidation_TriggersOnlyStandardDP0009()
    {
        var testCode = AttributeCode + @"
[NumericPrimitive<string>]
public readonly partial record struct {|#0:StrNum|} { }
";
        var test = new CSharpAnalyzerTest { TestCode = testCode };
        test.ExpectedDiagnostics.Add(
            new DiagnosticResult("DP0009", DiagnosticSeverity.Warning)
                .WithLocation(0)
                .WithArguments("StrNum"));
        await test.RunAsync();
    }

    [Fact]
    public async Task DP0009_PrimitiveWithShortcut_DoesNotTriggerDP0009()
    {
        var testCode = @"

" + AttributeCode + @"
[StringPrimitive]
[Email]
public readonly partial record struct UserId { }
";

        var test = new CSharpAnalyzerTest
        {
            TestCode = testCode,
        };

        await test.RunAsync();
    }
    [Fact]
    public async Task DP0009_PrimitiveWithoutValidation_AppliesCodeFix()
    {
        var testCode = @"

" + AttributeCode + @"
[StringPrimitive]
public readonly partial record struct {|DP0009:UserId|} { }
";

        var fixedCode = @"

" + AttributeCode + @"
[StringPrimitive]
[NotEmpty]
public readonly partial record struct UserId { }
";

        var test = new CSharpCodeFixTest
        {
            TestCode = testCode,
            FixedCode = fixedCode,
        };

        await test.RunAsync();
    }

    [Fact]
    public async Task DP0009_DatePrimitiveWithoutValidation_TriggersDP0009()
    {
        var testCode = AttributeCode + @"
[DatePrimitive]
public readonly partial record struct {|DP0009:BirthDate|} { }
";
        await new CSharpAnalyzerTest { TestCode = testCode }.RunAsync();
    }

    [Fact]
    public async Task DP0009_DatePrimitiveWithValidation_DoesNotTriggerDP0009()
    {
        var testCode = AttributeCode + @"
[DatePrimitive(PastOnly = true)]
public readonly partial record struct BirthDate { }
";
        await new CSharpAnalyzerTest { TestCode = testCode }.RunAsync();
    }

    [Fact]
    public async Task DP0009_StrongIdStringWithoutValidation_TriggersDP0009()
    {
        var testCode = AttributeCode + @"
[StrongId<string>]
public readonly partial record struct {|#0:UserId|} { }
";
        var test = new CSharpAnalyzerTest { TestCode = testCode };
        test.ExpectedDiagnostics.Add(
            new DiagnosticResult("DP0009", DiagnosticSeverity.Warning)
                .WithLocation(0)
                .WithArguments("UserId (StrongId<string> without length or format constraints — add [MinLength], [MaxLength], or [Regex])"));
        await test.RunAsync();
    }

    [Fact]
    public async Task DP0009_StrongIdStringWithValidation_DoesNotTriggerDP0009()
    {
        var testCode = AttributeCode + @"
[StrongId<string>]
[MinLength(1)]
public readonly partial record struct UserId { }
";
        await new CSharpAnalyzerTest { TestCode = testCode }.RunAsync();
    }

    [Fact]
    public async Task DP0009_StrongIdInt_DoesNotTriggerDP0009()
    {
        var testCode = AttributeCode + @"
[StrongId<int>]
public readonly partial record struct UserId { }
";
        await new CSharpAnalyzerTest { TestCode = testCode }.RunAsync();
    }

    [Fact]
    public async Task DP0009_NoAttributes_IsIgnored()
    {
        var testCode = @"
public readonly partial record struct UserId { }
";
        await new CSharpAnalyzerTest { TestCode = testCode }.RunAsync();
    }

    [Fact]
    public async Task DP0009_NonDomainAttribute_IsIgnored()
    {
        var testCode = @"
using System;

[Serializable]
public readonly partial record struct UserId { }
";
        await new CSharpAnalyzerTest { TestCode = testCode }.RunAsync();
    }

    [Fact]
    public async Task DP0009_DifferentNamespaceAttribute_IsIgnored()
    {
        var testCode = @"
namespace SomeOtherNamespace
{
    public class StringPrimitiveAttribute : System.Attribute {}
}
[SomeOtherNamespace.StringPrimitive]
public readonly partial record struct UserId { }
";
        await new CSharpAnalyzerTest { TestCode = testCode }.RunAsync();
    }

    [Fact]
    public async Task MultipleAttributes_IsCandidate_HitsBreak()
    {
        var testCode = AttributeCode + @"
[System.Serializable, StringPrimitive, NotEmpty]
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public readonly partial record struct UserId { }
";
        await new CSharpAnalyzerTest { TestCode = testCode }.RunAsync();
    }
    [Fact]
    public async Task DatePrimitive_NoValidation_TriggersDP0009()
    {
        var testCode = @"

" + AttributeCode + @"
[DatePrimitive]
public readonly partial record struct {|DP0009:Date1|} { }

[DatePrimitive(PastOnly = false)]
public readonly partial record struct {|DP0009:Date2|} { }

[DatePrimitive(FutureOnly = false)]
public readonly partial record struct {|DP0009:Date3|} { }

[DatePrimitive(PastOnly = true)]
public readonly partial record struct Date4 { }

[DatePrimitive(FutureOnly = true)]
public readonly partial record struct Date5 { }

[DatePrimitive(Format = ""yyyy"")]
public readonly partial record struct {|DP0009:Date6|} { }

[DatePrimitive(PastOnly = 1)]
public readonly partial record struct {|DP0009:Date7|} { }
";
        var test = new CSharpAnalyzerTest
        {
            TestCode = testCode,
            CompilerDiagnostics = CompilerDiagnostics.None // Ignore CS0029 Cannot implicitly convert type 'int' to 'bool'
        };
        await test.RunAsync();
    }

    [Fact]
    public async Task DP0009_GlobalNamespaceAttribute_IsIgnored()
    {
        var testCode = @"
using System;

public class StringPrimitiveAttribute : Attribute {}

[StringPrimitive]
public readonly partial record struct Date1 { }
";
        await new CSharpAnalyzerTest { TestCode = testCode }.RunAsync();
    }

    [Fact]
    public async Task DP0009_StringPrimitiveWithCustomValidator_DoesNotTriggerDP0009()
    {
        var testCode = AttributeCode + @"
public class MyStringValidator {}

[StringPrimitive]
[CustomValidator<MyStringValidator>]
public readonly partial record struct OrderCode { }
";
        await new CSharpAnalyzerTest { TestCode = testCode }.RunAsync();
    }

    [Fact]
    public async Task DP0009_NumericPrimitiveWithCustomValidator_DoesNotTriggerDP0009()
    {
        var testCode = AttributeCode + @"
public class MyNumericValidator {}

[NumericPrimitive<int>]
[CustomValidator<MyNumericValidator>]
public readonly partial record struct Quantity { }
";
        await new CSharpAnalyzerTest { TestCode = testCode }.RunAsync();
    }

    [Fact]
    public async Task DP0009_DatePrimitiveWithCustomValidator_DoesNotTriggerDP0009()
    {
        var testCode = AttributeCode + @"
public class MyDateValidator {}

[DatePrimitive]
[CustomValidator<MyDateValidator>]
public readonly partial record struct DeliveryDate { }
";
        await new CSharpAnalyzerTest { TestCode = testCode }.RunAsync();
    }

    [Fact]
    public async Task DP0009_StrongIdStringWithCustomValidator_DoesNotTriggerDP0009()
    {
        var testCode = AttributeCode + @"
public class MyIdValidator {}

[StrongId<string>]
[CustomValidator<MyIdValidator>]
public readonly partial record struct OrderId { }
";
        await new CSharpAnalyzerTest { TestCode = testCode }.RunAsync();
    }
}





