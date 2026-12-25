// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using EricksonLopez.DomainPrimitives.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

using CSharpAnalyzerTest = EricksonLopez.DomainPrimitives.Analyzers.Tests.Net80AnalyzerTest<EricksonLopez.DomainPrimitives.Analyzers.MissingValidationAnalyzer>;

namespace EricksonLopez.DomainPrimitives.Analyzers.Tests;

/// <summary>
/// Adversarial stress tests for MissingValidationAnalyzer and DP0009.
/// Validates false-positive resistance, false-negative resistance, stacked validators,
/// namespace qualification, and edge cases.
/// </summary>
public class AdversarialMissingValidationAnalyzerTests
{
    private const string AttributeCode = RoslynTestSnippets.AllAttributes;

    #region Category 1: False-Positive Resistance on StrongId<string> with CustomValidator

    [Fact]
    public async Task StrongIdString_WithSingleCustomValidator_DoesNotTriggerDP0009()
    {
        var testCode = AttributeCode + @"
public class OrderIdValidator {}

[StrongId<string>]
[CustomValidator<OrderIdValidator>]
public readonly partial record struct OrderId { }
";
        await new CSharpAnalyzerTest { TestCode = testCode }.RunAsync();
    }

    [Fact]
    public async Task StrongIdString_WithMultipleStackedCustomValidators_DoesNotTriggerDP0009()
    {
        var testCode = AttributeCode + @"
public class ValidatorA {}
public class ValidatorB {}

[StrongId<string>]
[CustomValidator<ValidatorA>]
[CustomValidator<ValidatorB>]
public readonly partial record struct OrderId { }
";
        await new CSharpAnalyzerTest { TestCode = testCode }.RunAsync();
    }

    [Fact]
    public async Task StrongIdString_CustomValidatorBeforeStrongId_DoesNotTriggerDP0009()
    {
        var testCode = AttributeCode + @"
public class ValidatorA {}

[CustomValidator<ValidatorA>]
[StrongId<string>]
public readonly partial record struct OrderId { }
";
        await new CSharpAnalyzerTest { TestCode = testCode }.RunAsync();
    }

    [Fact]
    public async Task StrongIdString_CombinedAttributeListSyntax_DoesNotTriggerDP0009()
    {
        var testCode = AttributeCode + @"
public class ValidatorA {}

[StrongId<string>, CustomValidator<ValidatorA>]
public readonly partial record struct OrderId { }
";
        await new CSharpAnalyzerTest { TestCode = testCode }.RunAsync();
    }

    [Fact]
    public async Task StrongIdString_WithCustomValidatorAndConstraintsStacked_DoesNotTriggerDP0009()
    {
        var testCode = AttributeCode + @"
public class ValidatorA {}

[StrongId<string>]
[MinLength(3)]
[MaxLength(20)]
[Regex(@""^[A-Z0-9]+$"")]
[CustomValidator<ValidatorA>]
public readonly partial record struct OrderId { }
";
        await new CSharpAnalyzerTest { TestCode = testCode }.RunAsync();
    }

    [Fact]
    public async Task StrongIdString_WithCustomValidatorAndNormalizationStacked_DoesNotTriggerDP0009()
    {
        var testCode = AttributeCode + @"
public class ValidatorA {}

[StrongId<string>]
[Trim]
[LowerCase]
[CustomValidator<ValidatorA>]
public readonly partial record struct OrderId { }
";
        await new CSharpAnalyzerTest { TestCode = testCode }.RunAsync();
    }

    [Fact]
    public async Task StrongIdString_RegularStructDeclaration_WithCustomValidator_DoesNotTriggerDP0009()
    {
        var testCode = AttributeCode + @"
public class ValidatorA {}

[StrongId<string>]
[CustomValidator<ValidatorA>]
public readonly partial struct RegularOrderId { }
";
        await new CSharpAnalyzerTest { TestCode = testCode }.RunAsync();
    }

    [Fact]
    public async Task StrongIdString_FullyQualifiedCustomValidator_DoesNotTriggerDP0009()
    {
        var testCode = AttributeCode + @"
public class ValidatorA {}

[StrongId<string>]
[EricksonLopez.DomainPrimitives.Validation.CustomValidator<ValidatorA>]
public readonly partial record struct OrderId { }
";
        await new CSharpAnalyzerTest { TestCode = testCode }.RunAsync();
    }

    #endregion

    #region Category 2: False-Negative Resistance on StrongId<string>

    [Fact]
    public async Task StrongIdString_Unconstrained_TriggersDP0009WithExpectedMessage()
    {
        var testCode = AttributeCode + @"
[StrongId<string>]
public readonly partial record struct {|#0:CustomerId|} { }
";
        var test = new CSharpAnalyzerTest { TestCode = testCode };
        test.ExpectedDiagnostics.Add(
            new DiagnosticResult("DP0009", DiagnosticSeverity.Warning)
                .WithLocation(0)
                .WithArguments("CustomerId (StrongId<string> without length or format constraints — add [MinLength], [MaxLength], or [Regex])"));
        await test.RunAsync();
    }

    [Fact]
    public async Task StrongIdString_WithUnrelatedAttribute_TriggersDP0009()
    {
        var testCode = AttributeCode + @"
[StrongId<string>]
[System.Serializable]
public readonly partial record struct {|#0:CustomerId|} { }
";
        var test = new CSharpAnalyzerTest { TestCode = testCode };
        test.ExpectedDiagnostics.Add(
            new DiagnosticResult("DP0009", DiagnosticSeverity.Warning)
                .WithLocation(0)
                .WithArguments("CustomerId (StrongId<string> without length or format constraints — add [MinLength], [MaxLength], or [Regex])"));
        await test.RunAsync();
    }

    [Fact]
    public async Task StrongIdString_WithForeignNamespaceCustomValidator_TriggersDP0009()
    {
        var testCode = AttributeCode + @"
namespace ForeignNamespace
{
    using System;
    public class CustomValidatorAttribute<T> : Attribute {}
}

public class ForeignValidator {}

[StrongId<string>]
[ForeignNamespace.CustomValidator<ForeignValidator>]
public readonly partial record struct {|#0:CustomerId|} { }
";
        var test = new CSharpAnalyzerTest { TestCode = testCode };
        test.ExpectedDiagnostics.Add(
            new DiagnosticResult("DP0009", DiagnosticSeverity.Warning)
                .WithLocation(0)
                .WithArguments("CustomerId (StrongId<string> without length or format constraints — add [MinLength], [MaxLength], or [Regex])"));
        await test.RunAsync();
    }

    [Fact]
    public async Task StrongIdString_WithForeignNamespaceMinLength_TriggersDP0009()
    {
        var testCode = AttributeCode + @"
namespace ForeignNamespace
{
    using System;
    public class MinLengthAttribute : Attribute { public MinLengthAttribute(int len) {} }
}

[StrongId<string>]
[ForeignNamespace.MinLength(5)]
public readonly partial record struct {|#0:CustomerId|} { }
";
        var test = new CSharpAnalyzerTest { TestCode = testCode };
        test.ExpectedDiagnostics.Add(
            new DiagnosticResult("DP0009", DiagnosticSeverity.Warning)
                .WithLocation(0)
                .WithArguments("CustomerId (StrongId<string> without length or format constraints — add [MinLength], [MaxLength], or [Regex])"));
        await test.RunAsync();
    }

    [Fact]
    public async Task StrongIdString_WithNonConstraintValidationAttribute_TriggersDP0009()
    {
        // NotEmptyAttribute is a validation attribute for primitives, but is NOT in StringIdConstraintAttributeNames.
        // Therefore StrongId<string> with ONLY [NotEmpty] must still trigger DP0009.
        var testCode = AttributeCode + @"
[StrongId<string>]
[NotEmpty]
public readonly partial record struct {|#0:CustomerId|} { }
";
        var test = new CSharpAnalyzerTest { TestCode = testCode };
        test.ExpectedDiagnostics.Add(
            new DiagnosticResult("DP0009", DiagnosticSeverity.Warning)
                .WithLocation(0)
                .WithArguments("CustomerId (StrongId<string> without length or format constraints — add [MinLength], [MaxLength], or [Regex])"));
        await test.RunAsync();
    }

    [Fact]
    public async Task StrongIdString_WithShortcutAttribute_TriggersDP0009()
    {
        // Shortcut attributes (like Email) are for primitives; StrongId<string> strictly requires StringIdConstraintAttributeNames.
        var testCode = AttributeCode + @"
[StrongId<string>]
[Email]
public readonly partial record struct {|#0:CustomerId|} { }
";
        var test = new CSharpAnalyzerTest { TestCode = testCode };
        test.ExpectedDiagnostics.Add(
            new DiagnosticResult("DP0009", DiagnosticSeverity.Warning)
                .WithLocation(0)
                .WithArguments("CustomerId (StrongId<string> without length or format constraints — add [MinLength], [MaxLength], or [Regex])"));
        await test.RunAsync();
    }

    [Fact]
    public async Task StrongIdString_WithOnlyNormalization_TriggersDP0009()
    {
        var testCode = AttributeCode + @"
[StrongId<string>]
[Trim]
[LowerCase]
public readonly partial record struct {|#0:CustomerId|} { }
";
        var test = new CSharpAnalyzerTest { TestCode = testCode };
        test.ExpectedDiagnostics.Add(
            new DiagnosticResult("DP0009", DiagnosticSeverity.Warning)
                .WithLocation(0)
                .WithArguments("CustomerId (StrongId<string> without length or format constraints — add [MinLength], [MaxLength], or [Regex])"));
        await test.RunAsync();
    }

    #endregion

    #region Category 3: False-Positive & False-Negative Invariants across Primitives

    [Fact]
    public async Task NonStringStrongId_WithoutConstraints_DoesNotTriggerDP0009()
    {
        var testCode = AttributeCode + @"
[StrongId<int>]
public readonly partial record struct IntId { }

[StrongId<long>]
public readonly partial record struct LongId { }

[StrongId<System.Guid>]
public readonly partial record struct GuidId { }
";
        await new CSharpAnalyzerTest { TestCode = testCode }.RunAsync();
    }

    [Fact]
    public async Task StringPrimitive_WithCustomValidator_DoesNotTriggerDP0009()
    {
        var testCode = AttributeCode + @"
public class ValidatorA {}

[StringPrimitive]
[CustomValidator<ValidatorA>]
public readonly partial record struct ShortCode { }
";
        await new CSharpAnalyzerTest { TestCode = testCode }.RunAsync();
    }

    [Fact]
    public async Task NumericPrimitive_WithCustomValidator_DoesNotTriggerDP0009()
    {
        var testCode = AttributeCode + @"
public class ValidatorA {}

[NumericPrimitive<int>]
[CustomValidator<ValidatorA>]
public readonly partial record struct Score { }
";
        await new CSharpAnalyzerTest { TestCode = testCode }.RunAsync();
    }

    [Fact]
    public async Task DatePrimitive_WithCustomValidator_DoesNotTriggerDP0009()
    {
        var testCode = AttributeCode + @"
public class ValidatorA {}

[DatePrimitive]
[CustomValidator<ValidatorA>]
public readonly partial record struct EventDate { }
";
        await new CSharpAnalyzerTest { TestCode = testCode }.RunAsync();
    }

    [Fact]
    public async Task StringPrimitive_Unconstrained_TriggersStandardDP0009()
    {
        var testCode = AttributeCode + @"
[StringPrimitive]
public readonly partial record struct {|#0:ShortCode|} { }
";
        var test = new CSharpAnalyzerTest { TestCode = testCode };
        test.ExpectedDiagnostics.Add(
            new DiagnosticResult("DP0009", DiagnosticSeverity.Warning)
                .WithLocation(0)
                .WithArguments("ShortCode"));
        await test.RunAsync();
    }

    [Fact]
    public async Task NumericPrimitive_Unconstrained_TriggersStandardDP0009()
    {
        var testCode = AttributeCode + @"
[NumericPrimitive<int>]
public readonly partial record struct {|#0:Score|} { }
";
        var test = new CSharpAnalyzerTest { TestCode = testCode };
        test.ExpectedDiagnostics.Add(
            new DiagnosticResult("DP0009", DiagnosticSeverity.Warning)
                .WithLocation(0)
                .WithArguments("Score"));
        await test.RunAsync();
    }

    [Fact]
    public async Task DatePrimitive_Unconstrained_TriggersStandardDP0009()
    {
        var testCode = AttributeCode + @"
[DatePrimitive]
public readonly partial record struct {|#0:EventDate|} { }
";
        var test = new CSharpAnalyzerTest { TestCode = testCode };
        test.ExpectedDiagnostics.Add(
            new DiagnosticResult("DP0009", DiagnosticSeverity.Warning)
                .WithLocation(0)
                .WithArguments("EventDate"));
        await test.RunAsync();
    }

    #endregion
}
