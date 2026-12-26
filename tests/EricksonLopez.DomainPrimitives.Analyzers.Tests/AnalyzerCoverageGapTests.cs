// Copyright © Erickson Lopez. MIT License.
using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace EricksonLopez.DomainPrimitives.Analyzers.Tests;

public sealed class AnalyzerCoverageGapTests
{
    [Fact]
    public async Task PrimitiveUsageAnalyzer_SelfInitializerAndEmptyArray_DoNotReportDP0007_WhileNonZeroArrayDoes()
    {
        var testCode = @"
using EricksonLopez.DomainPrimitives;
" + RoslynTestSnippets.BaseAttributes + @"
[ValueObject]
public readonly partial record struct MoneyAmount
{
    public decimal Amount { get; init; }
    public static MoneyAmount Zero() => new MoneyAmount { Amount = 0m };
    public static MoneyAmount ImplicitZero()
    {
        MoneyAmount m = new() { Amount = 0m };
        return m;
    }
}

public class Consumer
{
    public void Run()
    {
        var empty = new MoneyAmount[0];
        var nonZero = {|DP0007:new MoneyAmount[2]|};
    }
}
namespace System.Runtime.CompilerServices { public class IsExternalInit {} }
";
        var test = new Net80AnalyzerTest<PrimitiveUsageAnalyzer>
        {
            TestCode = testCode,
            CompilerDiagnostics = CompilerDiagnostics.None
        };
        await test.RunAsync();
    }

    [Fact]
    public async Task MissingValidationAnalyzer_WithAssemblyDefaultsNotEmptyOrMaxLength_SatisfiesValidation()
    {
        var notEmptyTest = new Net80AnalyzerTest<MissingValidationAnalyzer>
        {
            TestCode = @"
using EricksonLopez.DomainPrimitives;
[assembly: DomainPrimitivesDefaults(NotEmpty = true)]
[StringPrimitive]
public readonly partial record struct DefaultValidatedCode { }
"
        };
        notEmptyTest.TestState.Sources.Add(RoslynTestSnippets.AllAttributes);
        await notEmptyTest.RunAsync();

        var maxLenTest = new Net80AnalyzerTest<MissingValidationAnalyzer>
        {
            TestCode = @"
using EricksonLopez.DomainPrimitives;
[assembly: DomainPrimitivesDefaults(MaxLength = 50)]
[StringPrimitive]
public readonly partial record struct DefaultMaxLenCode { }
"
        };
        maxLenTest.TestState.Sources.Add(RoslynTestSnippets.AllAttributes);
        await maxLenTest.RunAsync();
    }

    [Fact]
    public async Task MissingValidationCodeFix_NumericAndStrongIdString_AppliesExpectedValidationAttributes()
    {
        const string extraRangeAttr = @"
namespace EricksonLopez.DomainPrimitives.Validation
{
    public class PrimitiveRangeAttribute : System.Attribute { public PrimitiveRangeAttribute(int min, int max) {} }
}
";
        var numericTest = (@"
using EricksonLopez.DomainPrimitives;
" + RoslynTestSnippets.AllAttributes + extraRangeAttr + @"
[NumericPrimitive<decimal>]
public readonly partial record struct {|DP0009:Amount|} { }
").ReplaceLineEndings();
        var numericFixed = (@"
using EricksonLopez.DomainPrimitives;
" + RoslynTestSnippets.AllAttributes + extraRangeAttr + @"
[NumericPrimitive<decimal>]
[PrimitiveRange(0, int.MaxValue)]
public readonly partial record struct Amount { }
").ReplaceLineEndings();
        await new Net80CodeFixTest<MissingValidationAnalyzer, MissingValidationCodeFixProvider>
        {
            TestCode = numericTest,
            FixedCode = numericFixed,
            CodeActionEquivalenceKey = "DP0009_AddRangeAttribute",
            CompilerDiagnostics = CompilerDiagnostics.None
        }.RunAsync();

        var strongIdTest = (@"
using EricksonLopez.DomainPrimitives;
" + RoslynTestSnippets.AllAttributes + @"
[StrongId<string>]
public readonly partial record struct {|DP0009:TenantCode|} { }
").ReplaceLineEndings();
        var strongIdFixed = (@"
using EricksonLopez.DomainPrimitives;
" + RoslynTestSnippets.AllAttributes + @"
[StrongId<string>]
[MinLength(1)]
public readonly partial record struct TenantCode { }
").ReplaceLineEndings();
        await new Net80CodeFixTest<MissingValidationAnalyzer, MissingValidationCodeFixProvider>
        {
            TestCode = strongIdTest,
            FixedCode = strongIdFixed,
            CodeActionEquivalenceKey = "DP0009_AddMinLengthAttribute",
            CompilerDiagnostics = CompilerDiagnostics.None
        }.RunAsync();
    }

    [Fact]
    public async Task DuplicatePrimitiveLogicAnalyzer_ValueObjectPropsSmartEnumMembersAndArrayTypeArgs_DetectsDuplicates()
    {
        var code = @"
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;
namespace EricksonLopez.DomainPrimitives
{
    public class TagValuesAttribute : System.Attribute
    {
        public TagValuesAttribute(System.Type t, string[] items, object? opt = null) { }
    }
}
" + RoslynTestSnippets.AllAttributes + @"
[ValueObject]
[TagValues(typeof(int), new[] { ""a"", ""b"" }, null)]
public readonly partial record struct FirstAddress
{
    public string Street { get; init; }
}

[ValueObject]
[TagValues(typeof(int), new[] { ""a"", ""b"" }, null)]
public readonly partial record struct {|DP0013:SecondAddress|}
{
    public string Street { get; init; }
}

[SmartEnum<int>]
public readonly partial record struct FirstStatus
{
    public static readonly FirstStatus Active = default;
}

[SmartEnum<int>]
public readonly partial record struct {|DP0013:SecondStatus|}
{
    public static readonly SecondStatus Active = default;
}
namespace System.Runtime.CompilerServices { public class IsExternalInit {} }
";
        await new Net80AnalyzerTest<DuplicatePrimitiveLogicAnalyzer>
        {
            TestCode = code,
            CompilerDiagnostics = CompilerDiagnostics.None
        }.RunAsync();
    }

    [Fact]
    public async Task ApiReviewAnalyzer_ShortcutCategoriesAndNoneDocumentationMode_HandlesNumericDateAndTrivia()
    {
        var code = @"
namespace EricksonLopez.DomainPrimitives
{
    public class MoneyAttribute : System.Attribute {}
    public class BirthDateAttribute : System.Attribute {}
}
namespace TestNs
{
    [EricksonLopez.DomainPrimitives.Money]
    public readonly partial record struct InvoiceTotal
    {
        /// <summary>Gets formatted amount.</summary>
        public string Format() => """";
    }

    [EricksonLopez.DomainPrimitives.BirthDate]
    public readonly partial record struct PersonBirthDate
    {
        /// <summary>Gets age.</summary>
        public int GetAge() => 0;
    }
}
";
        var test = new Net80AnalyzerTest<ApiReviewAnalyzer>
        {
            TestCode = code,
            CompilerDiagnostics = CompilerDiagnostics.None
        };
        test.SolutionTransforms.Add((solution, projectId) =>
        {
            var project = solution.GetProject(projectId)!;
            var parseOpts = ((CSharpParseOptions)project.ParseOptions!).WithDocumentationMode(DocumentationMode.None);
            return project.WithParseOptions(parseOpts).Solution;
        });
        await test.RunAsync();
    }

    [Fact]
    public async Task AttributeValidationAnalyzer_ShortcutNormalizationConflictsAndLongOrNegativeBounds_ReportsExpectedDiagnostics()
    {
        const string attrDefs = @"
namespace EricksonLopez.DomainPrimitives
{
    public class EmailAttribute : System.Attribute {}
    public class CountryCodeAttribute : System.Attribute {}
    public class UpperCaseAttribute : System.Attribute {}
    public class LowerCaseAttribute : System.Attribute {}
    public class DomainPrimitivesDefaultsAttribute : System.Attribute
    {
        public System.Type? ExceptionType { get; set; }
    }
}
namespace EricksonLopez.DomainPrimitives.Validation
{
    public class MinLengthAttribute : System.Attribute { public MinLengthAttribute(int v) {} }
    public class MaxLengthAttribute : System.Attribute { public MaxLengthAttribute(int v) {} }
    public class ExactLengthAttribute : System.Attribute { public ExactLengthAttribute(int v) {} }
    public class PrimitiveRangeAttribute : System.Attribute
    {
        public PrimitiveRangeAttribute(long min, long max) {}
        public PrimitiveRangeAttribute(double min, double max) {}
        public PrimitiveRangeAttribute(string min, string max) {}
        public bool MinExclusive { get; set; }
        public bool MaxExclusive { get; set; }
    }
}
";
        var code = @"
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;

[Email]
[UpperCase]
public readonly partial record struct {|DP0005:LowerShortcutConflict|} { }

[CountryCode]
[LowerCase]
public readonly partial record struct {|DP0005:UpperShortcutConflict|} { }

[{|DP0006:MinLength(-1)|}]
[{|DP0006:MaxLength(-2)|}]
[{|DP0006:ExactLength(-3)|}]
public readonly partial record struct NegativeLengths { }

[{|DP0006:PrimitiveRange(10L, 5L)|}]
[{|DP0006:PrimitiveRange(5L, 5L, MinExclusive = true)|}]
[{|DP0006:PrimitiveRange(5L, 5L, MaxExclusive = true)|}]
[{|DP0006:PrimitiveRange(5.0, 5.0, MinExclusive = true)|}]
[{|DP0006:PrimitiveRange(""5"", ""5"", MaxExclusive = true)|}]
public readonly partial record struct InvalidLongAndExclusiveRanges { }
";
        var test = new Net80AnalyzerTest<AttributeValidationAnalyzer>
        {
            TestCode = code,
            CompilerDiagnostics = CompilerDiagnostics.None
        };
        test.TestState.Sources.Add(attrDefs);
        await test.RunAsync();

        var assemblyDefaultsTest = new Net80AnalyzerTest<AttributeValidationAnalyzer>
        {
            TestCode = @"
using EricksonLopez.DomainPrimitives;

[assembly: {|DP0017:DomainPrimitivesDefaults(ExceptionType = typeof(AbstractInvalidException))|}]

public abstract class AbstractInvalidException : System.Exception
{
    protected AbstractInvalidException(string message) : base(message) {}
}
",
            CompilerDiagnostics = CompilerDiagnostics.None
        };
        assemblyDefaultsTest.TestState.Sources.Add(attrDefs);
        await assemblyDefaultsTest.RunAsync();
    }

    [Fact]
    public async Task ApiReviewAnalyzerAndCodeFix_StringShortcutMultiLineDocsAndCreateCollision_HandlesAllPaths()
    {
        var code = @"
namespace EricksonLopez.DomainPrimitives
{
    public class EmailAttribute : System.Attribute {}
}
namespace TestNs
{
    [EricksonLopez.DomainPrimitives.Email]
    public readonly partial record struct ContactEmail
    {
        /** Multi-line doc comment without xml root triggers GetDocumentationCommentXml fallback. */
        public string Normalize() => """";

        /// <summary>Creates from int.</summary>
        public static ContactEmail Create(int raw) => default;

        /// <summary>Colliding factory.</summary>
        public static ContactEmail {|DP0016:Build|}(int raw) => default;
    }
}
";
        var test = new Net80CodeFixTest<ApiReviewAnalyzer, ApiReviewCodeFixProvider>
        {
            TestCode = code,
            FixedCode = code,
            CompilerDiagnostics = CompilerDiagnostics.None
        };
        await test.RunAsync();
    }

    [Fact]
    public void ApiReviewCodeFixProvider_GetMemberNameAndXmlTrivia_ReturnsExpectedValues()
    {
        var tree = CSharpSyntaxTree.ParseText("public struct S { public int Prop { get; } public int Field = 1; public event System.Action? Ev; }");
        var root = tree.GetRoot();
        var members = root.DescendantNodes().OfType<Microsoft.CodeAnalysis.CSharp.Syntax.MemberDeclarationSyntax>().ToList();
        var prop = members.OfType<Microsoft.CodeAnalysis.CSharp.Syntax.PropertyDeclarationSyntax>().Single();
        var field = members.OfType<Microsoft.CodeAnalysis.CSharp.Syntax.FieldDeclarationSyntax>().Single();
        var ev = members.OfType<Microsoft.CodeAnalysis.CSharp.Syntax.EventFieldDeclarationSyntax>().Single();

        Assert.Equal("Prop", ApiReviewCodeFixProvider.GetMemberName(prop));
        Assert.Equal("Field", ApiReviewCodeFixProvider.GetMemberName(field));
        Assert.Equal("member", ApiReviewCodeFixProvider.GetMemberName(ev));
        Assert.Contains("Gets or sets the Prop.", ApiReviewCodeFixProvider.CreateXmlDocTrivia(prop).ToFullString());
    }

    [Fact]
    public async Task DuplicatePrimitiveLogicAnalyzer_StrongIdAndNonDomainTypes_IgnoresStrongIdsAndEmptySignatures()
    {
        var code = @"
using EricksonLopez.DomainPrimitives;
" + RoslynTestSnippets.AllAttributes + @"
[StrongId<int>]
public readonly partial record struct FirstOrderId { }

[StrongId<int>]
public readonly partial record struct SecondOrderId { }

public class PlainNonPrimitive { }
";
        await new Net80AnalyzerTest<DuplicatePrimitiveLogicAnalyzer>
        {
            TestCode = code,
            CompilerDiagnostics = CompilerDiagnostics.None
        }.RunAsync();

        var tree = CSharpSyntaxTree.ParseText("public class Plain { }");
        var compilation = CSharpCompilation.Create(
            "DupSigTest",
            new[] { tree },
            new[] { MetadataReference.CreateFromFile(typeof(object).Assembly.Location) });
        var plainSymbol = compilation.GetTypeByMetadataName("Plain")!;
        Assert.Equal(string.Empty, DuplicatePrimitiveLogicAnalyzer.GetAttributeSignature(plainSymbol));
    }

    [Fact]
    public async Task StringComparisonCodeFix_CastExpressionComparison_WrapsCastWithParentheses()
    {
        var testCode = (@"
using EricksonLopez.DomainPrimitives;
namespace EricksonLopez.DomainPrimitives
{
    public interface IDomainPrimitive<T> {}
}
" + RoslynTestSnippets.BaseAttributes + @"
[StringPrimitive]
public readonly partial record struct TagName : IDomainPrimitive<string>
{
    public string Value => """";
    public static explicit operator TagName(int raw) => default;
}

public class CastConsumer
{
    public bool Check(int obj)
    {
        return {|DP0010:(TagName)obj == ""x""|};
    }
}
").ReplaceLineEndings();

        var fixedCode = (@"
using EricksonLopez.DomainPrimitives;
namespace EricksonLopez.DomainPrimitives
{
    public interface IDomainPrimitive<T> {}
}
" + RoslynTestSnippets.BaseAttributes + @"
[StringPrimitive]
public readonly partial record struct TagName : IDomainPrimitive<string>
{
    public string Value => """";
    public static explicit operator TagName(int raw) => default;
}

public class CastConsumer
{
    public bool Check(int obj)
    {
        return ((TagName)obj).Value == ""x"";
    }
}
").ReplaceLineEndings();

        await new Net80CodeFixTest<StringComparisonAnalyzer, StringComparisonCodeFixProvider>
        {
            TestCode = testCode,
            FixedCode = fixedCode,
            CodeActionEquivalenceKey = "DP0010_FixComparison",
            CompilerDiagnostics = CompilerDiagnostics.None
        }.RunAsync();
    }

    [Fact]
    public async Task DuplicatePrimitiveLogicAnalyzer_DirectSignaturesAndOrderingAndModifiers_KillsSignatureMutants()
    {
        var source = @"
using System;
using EricksonLopez.DomainPrimitives;
namespace EricksonLopez.DomainPrimitives
{
    public class ValueObjectAttribute : Attribute {}
    public class SmartEnumAttribute<T> : Attribute {}
    public class StringPrimitiveAttribute : Attribute {}
    public class TagValuesAttribute : Attribute
    {
        public TagValuesAttribute(Type t, string[] items, object? opt = null) {}
    }
}
namespace AlphaNs
{
    [ValueObject]
    [TagValues(typeof(AlphaNs.SharedVo), new[] { ""a"", ""b"" }, 42)]
    public readonly partial record struct SharedVo
    {
        public string AProp { get; init; }
        public int BProp { get; init; }
        public static string StaticProp { get; init; }
        private string PrivateProp { get; init; }
    }

    [SmartEnum<int>]
    public readonly partial record struct SharedEnum
    {
        public static readonly SharedEnum First = default;
        public static SharedEnum SecondProp => default;
        private static readonly SharedEnum HiddenField = default;
        public static int NonSelfStatic => 0;
        public SharedEnum InstanceProp => default;
    }
}
namespace ZetaNs
{
    [ValueObject]
    [TagValues(typeof(AlphaNs.SharedVo), new[] { ""a"", ""b"" }, 42)]
    public readonly partial record struct SharedVo
    {
        public string AProp { get; init; }
        public int BProp { get; init; }
    }

    [ValueObject]
    public readonly partial record struct DifferentVo
    {
        public string AProp { get; init; }
    }

    [SmartEnum<int>]
    public readonly partial record struct SharedEnum
    {
        public static readonly SharedEnum First = default;
        public static SharedEnum SecondProp => default;
    }

    [StringPrimitive]
    public readonly partial record struct UniqueStringPrim {}
}
";
        var tree = CSharpSyntaxTree.ParseText(source);
        var comp = CSharpCompilation.Create(
            "DupDirect",
            new[] { tree },
            new[] { MetadataReference.CreateFromFile(typeof(object).Assembly.Location) });

        var alphaVo = comp.GetTypeByMetadataName("AlphaNs.SharedVo")!;
        var zetaVo = comp.GetTypeByMetadataName("ZetaNs.SharedVo")!;
        var diffVo = comp.GetTypeByMetadataName("ZetaNs.DifferentVo")!;
        var alphaEnum = comp.GetTypeByMetadataName("AlphaNs.SharedEnum")!;
        var zetaEnum = comp.GetTypeByMetadataName("ZetaNs.SharedEnum")!;
        var uniquePrim = comp.GetTypeByMetadataName("ZetaNs.UniqueStringPrim")!;

        var alphaVoSig = DuplicatePrimitiveLogicAnalyzer.GetAttributeSignature(alphaVo);
        var zetaVoSig = DuplicatePrimitiveLogicAnalyzer.GetAttributeSignature(zetaVo);
        var diffVoSig = DuplicatePrimitiveLogicAnalyzer.GetAttributeSignature(diffVo);
        var alphaEnumSig = DuplicatePrimitiveLogicAnalyzer.GetAttributeSignature(alphaEnum);
        var zetaEnumSig = DuplicatePrimitiveLogicAnalyzer.GetAttributeSignature(zetaEnum);
        var uniqueSig = DuplicatePrimitiveLogicAnalyzer.GetAttributeSignature(uniquePrim);

        Assert.Equal(alphaVoSig, zetaVoSig);
        Assert.NotEqual(alphaVoSig, diffVoSig);
        Assert.Contains("VOProps[string:AProp,int:BProp]", alphaVoSig);
        Assert.DoesNotContain("StaticProp", alphaVoSig);
        Assert.DoesNotContain("PrivateProp", alphaVoSig);

        Assert.Equal(alphaEnumSig, zetaEnumSig);
        Assert.Contains("EnumMembers[First,SecondProp]", alphaEnumSig);
        Assert.DoesNotContain("HiddenField", alphaEnumSig);
        Assert.DoesNotContain("NonSelfStatic", alphaEnumSig);
        Assert.DoesNotContain("InstanceProp", alphaEnumSig);
        Assert.Contains("TagValuesAttribute(", alphaVoSig);
        Assert.Contains("SmartEnumAttribute<int>()", alphaEnumSig);
        Assert.Equal("StringPrimitiveAttribute(){}", uniqueSig);
        var formattedType = DuplicatePrimitiveLogicAnalyzer.GetAttributeSignature(alphaVo);
        Assert.Contains("[a,b],42", formattedType);
        Assert.Contains("global::AlphaNs.SharedVo", formattedType);

        await new Net80AnalyzerTest<DuplicatePrimitiveLogicAnalyzer>
        {
            TestCode = source,
            ExpectedDiagnostics =
            {
                new DiagnosticResult("DP0013", DiagnosticSeverity.Info).WithSpan(53, 43, 53, 53).WithArguments("SharedEnum", "SharedEnum"),
                new DiagnosticResult("DP0013", DiagnosticSeverity.Info).WithSpan(40, 43, 40, 51).WithArguments("SharedVo", "SharedVo")
            },
            CompilerDiagnostics = CompilerDiagnostics.None
        }.RunAsync();
    }

    [Fact]
    public async Task AttributeValidationAnalyzer_BoundaryZeroInclusiveAndDoubleNaN_KillsBoundaryMutants()
    {
        const string attrDefs = @"
namespace EricksonLopez.DomainPrimitives.Validation
{
    public class MinLengthAttribute : System.Attribute { public MinLengthAttribute(int v) {} }
    public class MaxLengthAttribute : System.Attribute { public MaxLengthAttribute(int v) {} }
    public class ExactLengthAttribute : System.Attribute { public ExactLengthAttribute(int v) {} }
    public class LengthAttribute : System.Attribute { public LengthAttribute(int min, int max) {} }
    public class PrimitiveRangeAttribute : System.Attribute
    {
        public PrimitiveRangeAttribute(int min, int max) {}
        public PrimitiveRangeAttribute(long min, long max) {}
        public PrimitiveRangeAttribute(double min, double max) {}
        public PrimitiveRangeAttribute(string min, string max) {}
        public bool MinExclusive { get; set; }
        public bool MaxExclusive { get; set; }
        public bool UnrelatedFlag { get; set; }
    }
}
";
        var code = @"
using EricksonLopez.DomainPrimitives.Validation;

[MinLength(0)]
[MaxLength(0)]
[ExactLength(0)]
[Length(0, 10)]
[PrimitiveRange(5, 5)]
[PrimitiveRange(5, 5, MinExclusive = false, MaxExclusive = false, UnrelatedFlag = true)]
[PrimitiveRange(1, 10, MinExclusive = true)]
[PrimitiveRange(5L, 5L)]
public readonly partial record struct ValidZeroAndInclusive { }

[{|DP0006:MinLength(-1)|}]
[{|DP0006:MaxLength(-2)|}]
[{|DP0006:ExactLength(-3)|}]
[{|DP0006:PrimitiveRange(double.NaN, 10.0)|}]
[{|DP0006:PrimitiveRange(0.0, double.NaN)|}]
[{|DP0006:PrimitiveRange(5, 5, MinExclusive = true)|}]
[{|DP0006:PrimitiveRange(5, 5, MaxExclusive = true)|}]
public readonly partial record struct InvalidNaNAndEqualExclusive { }
";
        var test = new Net80AnalyzerTest<AttributeValidationAnalyzer>
        {
            TestCode = code,
            CompilerDiagnostics = CompilerDiagnostics.None
        };
        test.TestState.Sources.Add(attrDefs);
        await test.RunAsync();
    }

    [Fact]
    public async Task StructAndApiReviewAndUsageAnalyzers_CrossLibraryNamespacesAndBudgets_KillsMutants()
    {
        var nonDomainCode = @"
namespace OtherLib
{
    public class StringPrimitiveAttribute : System.Attribute {}
    public class EmailAttribute : System.Attribute {}
    public class ValueObjectAttribute : System.Attribute {}
}
namespace Consumer
{
    [OtherLib.Email]
    public class NotDomainClass
    {
        public void Method()
        {
            var x = new OtherValueObject();
            var y = new OtherValueObject[2];
        }
    }

    [OtherLib.StringPrimitive]
    public struct NonPartialOther { }

    [OtherLib.ValueObject]
    public struct OtherValueObject { }
}
";
        await new Net80AnalyzerTest<StructDeclarationAnalyzer> { TestCode = nonDomainCode, CompilerDiagnostics = CompilerDiagnostics.None }.RunAsync();
        await new Net80AnalyzerTest<ApiReviewAnalyzer> { TestCode = nonDomainCode, CompilerDiagnostics = CompilerDiagnostics.None }.RunAsync();
        await new Net80AnalyzerTest<PrimitiveUsageAnalyzer> { TestCode = nonDomainCode, CompilerDiagnostics = CompilerDiagnostics.None }.RunAsync();

        var smartEnumStructCode = @"
namespace EricksonLopez.DomainPrimitives { public class SmartEnumAttribute<T> : System.Attribute {} }
namespace Consumer
{
    [EricksonLopez.DomainPrimitives.SmartEnum<int>]
    public class {|DP0003:BadSmartEnumClass|} { }
}
";
        await new Net80AnalyzerTest<StructDeclarationAnalyzer> { TestCode = smartEnumStructCode, CompilerDiagnostics = CompilerDiagnostics.None }.RunAsync();

        var budgetMembers24 = string.Join("\n", Enumerable.Range(1, 24).Select(i => $"/// <summary>P{i}</summary>\npublic int P{i} {{ get; init; }}"));
        var dateBudgetCode = @"
namespace EricksonLopez.DomainPrimitives { public class BirthDateAttribute : System.Attribute {} }
namespace Consumer
{
    [EricksonLopez.DomainPrimitives.BirthDate]
    public readonly partial record struct {|DP0014:OverBudgetDate|}
    {
" + budgetMembers24 + @"
    }
}
";
        await new Net80AnalyzerTest<ApiReviewAnalyzer> { TestCode = dateBudgetCode, CompilerDiagnostics = CompilerDiagnostics.None }.RunAsync();

        var budgetMembers26 = string.Join("\n", Enumerable.Range(1, 26).Select(i => $"/// <summary>P{i}</summary>\npublic int P{i} {{ get; init; }}"));
        var budgetMembers28 = string.Join("\n", Enumerable.Range(1, 28).Select(i => $"/// <summary>P{i}</summary>\npublic int P{i} {{ get; init; }}"));
        var numericBudgetCode = @"
namespace EricksonLopez.DomainPrimitives { public class MoneyAttribute : System.Attribute {} }
namespace Consumer
{
    [EricksonLopez.DomainPrimitives.Money]
    public readonly partial record struct UnderBudgetMoney
    {
" + budgetMembers26 + @"
    }

    [EricksonLopez.DomainPrimitives.Money]
    public readonly partial record struct {|DP0014:OverBudgetMoney|}
    {
" + budgetMembers28 + @"
    }
}
";
        await new Net80AnalyzerTest<ApiReviewAnalyzer> { TestCode = numericBudgetCode, CompilerDiagnostics = CompilerDiagnostics.None }.RunAsync();

        var smartEnumMembers13 = string.Join("\n", Enumerable.Range(1, 13).Select(i => $"/// <summary>P{i}</summary>\npublic int P{i} {{ get; init; }}"));
        var smartEnumBudgetCode = @"
namespace EricksonLopez.DomainPrimitives { public class SmartEnumAttribute<T> : System.Attribute {} }
namespace Consumer
{
    [EricksonLopez.DomainPrimitives.SmartEnum<int>]
    public readonly partial record struct {|DP0014:OverBudgetSmartEnum|}
    {
" + smartEnumMembers13 + @"
    }
}
";
        await new Net80AnalyzerTest<ApiReviewAnalyzer> { TestCode = smartEnumBudgetCode, CompilerDiagnostics = CompilerDiagnostics.None }.RunAsync();

        var nonCollidingRenameCode = @"
namespace EricksonLopez.DomainPrimitives { public class EmailAttribute : System.Attribute {} }
namespace Consumer
{
    [EricksonLopez.DomainPrimitives.Email]
    public readonly partial record struct ContactEmail
    {
        /// <summary>Creates from string.</summary>
        public static ContactEmail Create(string raw) => default;

        /// <summary>Builds from int.</summary>
        public static ContactEmail {|DP0016:Make|}(int raw) => default;
    }
}
";
        var fixedRenameCode = nonCollidingRenameCode.Replace("{|DP0016:Make|}", "Create", System.StringComparison.Ordinal);
        await new Net80CodeFixTest<ApiReviewAnalyzer, ApiReviewCodeFixProvider>
        {
            TestCode = nonCollidingRenameCode,
            FixedCode = fixedRenameCode,
            CodeActionEquivalenceKey = "RenameFactoryMethod",
            CompilerDiagnostics = CompilerDiagnostics.None
        }.RunAsync();

        var emptyDocAndWhitelistCode = @"
namespace EricksonLopez.DomainPrimitives { public class EmailAttribute : System.Attribute {} }
namespace Consumer
{
    [EricksonLopez.DomainPrimitives.Email]
    public readonly partial record struct DocTest
    {
        public void {|DP0015:NoDocMethod|}() {}
    }
}
";
        await new Net80AnalyzerTest<ApiReviewAnalyzer> { TestCode = emptyDocAndWhitelistCode, CompilerDiagnostics = CompilerDiagnostics.None }.RunAsync();
    }

    [Fact]
    public async Task MissingValidationAndPrimitiveUsage_DefaultsAndInsideTypeAndTwoDimArray_KillsMutants()
    {
        const string attrDefs = @"
namespace EricksonLopez.DomainPrimitives
{
    public class DomainPrimitivesDefaultsAttribute : System.Attribute
    {
        public bool NotEmpty { get; set; }
        public int MaxLength { get; set; }
    }
    public class NumericPrimitiveAttribute<T> : System.Attribute {}
    public class StringPrimitiveAttribute : System.Attribute {}
    public class ValueObjectAttribute : System.Attribute {}
}
namespace EricksonLopez.DomainPrimitives.Validation
{
    public class PrimitiveRangeAttribute : System.Attribute { public PrimitiveRangeAttribute(int a, int b) {} }
    public class MinLengthAttribute : System.Attribute { public MinLengthAttribute(int v) {} }
}
";
        var missingValidationCode = @"
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;

[assembly: DomainPrimitivesDefaults(NotEmpty = false, MaxLength = 0)]

[NumericPrimitive<int>]
[PrimitiveRange(0, 10)]
public readonly partial record struct ValidNumeric { }

[StringPrimitive]
public readonly partial record struct {|DP0009:UnvalidatedString|} { }
";
        var mvTest1 = new Net80AnalyzerTest<MissingValidationAnalyzer> { TestCode = missingValidationCode, CompilerDiagnostics = CompilerDiagnostics.None };
        mvTest1.TestState.Sources.Add(attrDefs);
        await mvTest1.RunAsync();

        var notEmptyOnNumericCode = @"
using EricksonLopez.DomainPrimitives;

[assembly: DomainPrimitivesDefaults(NotEmpty = true)]

[NumericPrimitive<int>]
public readonly partial record struct {|DP0009:UnvalidatedNumeric|} { }
";
        var mvTest2 = new Net80AnalyzerTest<MissingValidationAnalyzer> { TestCode = notEmptyOnNumericCode, CompilerDiagnostics = CompilerDiagnostics.None };
        mvTest2.TestState.Sources.Add(attrDefs);
        await mvTest2.RunAsync();

        var usageCode = @"
using EricksonLopez.DomainPrimitives;
namespace EricksonLopez.DomainPrimitives { public interface IGuidStrongId {} }
" + RoslynTestSnippets.BaseAttributes + @"
public readonly struct GuidOnlyId : IGuidStrongId
{
    public GuidOnlyId(int x) {}
}

[ValueObject]
public readonly partial record struct BoxVo
{
    public int Width { get; init; }
    public BoxVo(int width) { Width = width; }
    public static BoxVo BuildExplicit() => new BoxVo { Width = 5 };
    public static BoxVo BuildImplicit()
    {
        BoxVo b = new() { Width = 7 };
        return b;
    }
    public static void BadInsideEmptyInit()
    {
        var e1 = {|DP0007:new BoxVo() {}|};
        BoxVo e2 = {|DP0007:new() {}|};
    }
}

public class ExternalCaller
{
    public void Run()
    {
        var ok = new BoxVo(3);
        var okGuid = new GuidOnlyId(1);
        var badGuid = {|DP0007:new GuidOnlyId()|};
        var twoD = {|DP0007:new BoxVo[2, 2]|};
        var jagged = new BoxVo[2][];
        var emptyZero = new BoxVo[0];
        var badExplicit = {|DP0007:new BoxVo()|};
        var badInit = {|DP0007:new BoxVo { Width = 5 }|};
        BoxVo badImplicit = {|DP0007:new()|};
        BoxVo badImplicitInit = {|DP0007:new() { Width = 5 }|};
    }
}
namespace System.Runtime.CompilerServices { public class IsExternalInit {} }
";
        await new Net80AnalyzerTest<PrimitiveUsageAnalyzer> { TestCode = usageCode, CompilerDiagnostics = CompilerDiagnostics.None }.RunAsync();
    }

    [Fact]
    public async Task AdditionalCodeFixAndAttributeValidation_EmptyInstanceConditionalArgAndExactLength_KillsMutants()
    {
        var condArgTest = (@"
using EricksonLopez.DomainPrimitives;
namespace EricksonLopez.DomainPrimitives { public interface IDomainPrimitive<T> {} }
" + RoslynTestSnippets.BaseAttributes + @"
[StringPrimitive]
public readonly partial record struct TagName : IDomainPrimitive<string>
{
    public string Value => """";
    public static implicit operator string(TagName v) => v.Value;
}

public class ArgConsumer
{
    public void Accept(string s) {}
    public void Run(TagName a, TagName b, bool flag)
    {
        Accept({|DP0011:flag ? a : b|});
    }
}
").ReplaceLineEndings();
        var condArgFixed = (@"
using EricksonLopez.DomainPrimitives;
namespace EricksonLopez.DomainPrimitives { public interface IDomainPrimitive<T> {} }
" + RoslynTestSnippets.BaseAttributes + @"
[StringPrimitive]
public readonly partial record struct TagName : IDomainPrimitive<string>
{
    public string Value => """";
    public static implicit operator string(TagName v) => v.Value;
}

public class ArgConsumer
{
    public void Accept(string s) {}
    public void Run(TagName a, TagName b, bool flag)
    {
        Accept((flag ? a : b).Value);
    }
}
").ReplaceLineEndings();

        await new Net80CodeFixTest<StringComparisonAnalyzer, StringComparisonCodeFixProvider>
        {
            TestCode = condArgTest,
            FixedCode = condArgFixed,
            CodeActionEquivalenceKey = "DP0011_AppendValueAccess",
            CompilerDiagnostics = CompilerDiagnostics.None
        }.RunAsync();

        var emptyInstanceTest = (@"
using EricksonLopez.DomainPrimitives;
" + RoslynTestSnippets.BaseAttributes + @"
[ValueObject]
public readonly partial record struct ItemVo
{
    public ItemVo(int x) {}
    public int Empty => 0;
    public static ItemVo Create(int x) => new ItemVo(x);
}

public class ItemConsumer
{
    public void Run()
    {
        var x = {|DP0007:new ItemVo()|};
    }
}
").ReplaceLineEndings();
        var emptyInstanceFixed = (@"
using EricksonLopez.DomainPrimitives;
" + RoslynTestSnippets.BaseAttributes + @"
[ValueObject]
public readonly partial record struct ItemVo
{
    public ItemVo(int x) {}
    public int Empty => 0;
    public static ItemVo Create(int x) => new ItemVo(x);
}

public class ItemConsumer
{
    public void Run()
    {
        var x = ItemVo.Create(default!);
    }
}
").ReplaceLineEndings();

        await new Net80CodeFixTest<PrimitiveUsageAnalyzer, PrimitiveUsageCodeFixProvider>
        {
            TestCode = emptyInstanceTest,
            FixedCode = emptyInstanceFixed,
            CodeActionEquivalenceKey = "DP0007_UseCreateWithArg",
            CompilerDiagnostics = CompilerDiagnostics.None
        }.RunAsync();

        const string exactDefs = @"
namespace EricksonLopez.DomainPrimitives.Validation
{
    public class ExactLengthAttribute : System.Attribute
    {
        public ExactLengthAttribute() {}
        public ExactLengthAttribute(int v) {}
    }
    public class OtherArgAttrAttribute : System.Attribute { public OtherArgAttrAttribute(int v) {} }
    public class MinLengthAttribute : System.Attribute { public MinLengthAttribute(int v) {} }
    public class MaxLengthAttribute : System.Attribute { public MaxLengthAttribute(int v) {} }
}
";
        var exactTest = new Net80AnalyzerTest<AttributeValidationAnalyzer>
        {
            TestCode = @"
using EricksonLopez.DomainPrimitives.Validation;
[ExactLength()]
[ExactLength(-3)]
[OtherArgAttr(-1)]
[MinLength(-1)]
[MaxLength(-2)]
public readonly partial record struct ExactAndArgsTest { }
",
            ExpectedDiagnostics =
            {
                new DiagnosticResult("DP0006", DiagnosticSeverity.Error).WithSpan(4, 2, 4, 17).WithArguments("0", "-3"),
                new DiagnosticResult("DP0006", DiagnosticSeverity.Error).WithSpan(6, 2, 6, 15).WithArguments("-1", "0"),
                new DiagnosticResult("DP0006", DiagnosticSeverity.Error).WithSpan(7, 2, 7, 15).WithArguments("0", "-2")
            },
            CompilerDiagnostics = CompilerDiagnostics.None
        };
        exactTest.TestState.Sources.Add(exactDefs);
        await exactTest.RunAsync();
    }

    [Fact]
    public async Task CodeFixTitlesAndNoSuffixAttributeAndGeneratedFiles_KillsRemainingMutants()
    {
        // 1. Attribute class without "Attribute" suffix triggers DP0014 with ValueObject budget (20 + props)
        var noSuffixMembers = string.Join("\n", Enumerable.Range(1, 21).Select(i => $"/// <summary>M{i}</summary>\npublic void M{i}() {{}}"));
        var noSuffixCode = @"
namespace EricksonLopez.DomainPrimitives { public class ValueObject : System.Attribute {} }
namespace Consumer
{
    [EricksonLopez.DomainPrimitives.ValueObject]
    public readonly partial record struct {|DP0014:NoSuffixVo|}
    {
" + noSuffixMembers + @"
    }
}
";
        await new Net80AnalyzerTest<ApiReviewAnalyzer> { TestCode = noSuffixCode, CompilerDiagnostics = CompilerDiagnostics.None }.RunAsync();

        // 2. DuplicatePrimitiveLogicAnalyzer: 2-type-arg generic attribute + .g.cs exclusion + PublicConstructorBypassAnalyzer .g.cs
        var multiTypeTree = CSharpSyntaxTree.ParseText(@"
namespace EricksonLopez.DomainPrimitives
{
    public class PairAttrAttribute<T1, T2> : System.Attribute {}
}
[EricksonLopez.DomainPrimitives.PairAttr<int, string>]
public readonly partial record struct PairVo;
");
        var pairComp = CSharpCompilation.Create("PairTest", new[] { multiTypeTree }, new[] { MetadataReference.CreateFromFile(typeof(object).Assembly.Location) });
        var pairSig = DuplicatePrimitiveLogicAnalyzer.GetAttributeSignature(pairComp.GetTypeByMetadataName("PairVo")!);
        Assert.Contains("<int,string>", pairSig);

        var dupGenTest = new Net80AnalyzerTest<DuplicatePrimitiveLogicAnalyzer> { CompilerDiagnostics = CompilerDiagnostics.None };
        dupGenTest.TestState.Sources.Add(("Normal.cs", @"
namespace EricksonLopez.DomainPrimitives { public class StringPrimitiveAttribute : System.Attribute {} }
[EricksonLopez.DomainPrimitives.StringPrimitive]
public readonly partial record struct SourceDup;
"));
        dupGenTest.TestState.Sources.Add(("Generated.g.cs", @"
[EricksonLopez.DomainPrimitives.StringPrimitive]
public readonly partial record struct GenDup;
"));
        await dupGenTest.RunAsync();

        var bypassGenTest = new Net80AnalyzerTest<PublicConstructorBypassAnalyzer> { CompilerDiagnostics = CompilerDiagnostics.None };
        bypassGenTest.TestState.Sources.Add(("Normal.cs", @"
namespace EricksonLopez.DomainPrimitives { public class StringPrimitiveAttribute : System.Attribute {} }
[EricksonLopez.DomainPrimitives.StringPrimitive]
public readonly partial record struct MyPrim
{
    public {|DP0012:MyPrim|}(string s) {}
}
"));
        bypassGenTest.TestState.Sources.Add(("Generated.g.cs", @"
[EricksonLopez.DomainPrimitives.StringPrimitive]
public readonly partial record struct GenPrim
{
    public GenPrim(string s) {}
}
"));
        await bypassGenTest.RunAsync();

        // 3. Verify exact CodeAction titles & filtering on PrimitiveUsageCodeFixProvider and MissingValidationCodeFixProvider
        using var workspace = new Microsoft.CodeAnalysis.AdhocWorkspace();
        var projId = ProjectId.CreateNewId();
        var solution = workspace.CurrentSolution
            .AddProject(projId, "FixProbe", "FixProbe", LanguageNames.CSharp)
            .AddMetadataReference(projId, MetadataReference.CreateFromFile(typeof(object).Assembly.Location))
            .WithProjectCompilationOptions(projId, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var docId = DocumentId.CreateNewId(projId);
        var probeSrc = @"
namespace EricksonLopez.DomainPrimitives
{
    public class ValueObjectAttribute : System.Attribute {}
    public class NumericPrimitiveAttribute<T> : System.Attribute {}
    public class StrongIdAttribute<T> : System.Attribute {}
}
[EricksonLopez.DomainPrimitives.ValueObject]
public readonly partial record struct ProbeVo
{
    public int Empty => 0;
    public static ProbeVo Create(int v) => new ProbeVo(v);
    public ProbeVo(int v) {}
}
[EricksonLopez.DomainPrimitives.NumericPrimitive<int>]
public readonly partial record struct ProbeNum {}
[EricksonLopez.DomainPrimitives.StrongId<string>]
public readonly partial record struct ProbeStrId {}
public class Caller
{
    public void Run() { var x = new ProbeVo(); }
}
";
        solution = solution.AddDocument(docId, "Probe.cs", probeSrc);
        var doc = solution.GetDocument(docId)!;
        var root = await doc.GetSyntaxRootAsync();

        var objCreation = root!.DescendantNodes().OfType<Microsoft.CodeAnalysis.CSharp.Syntax.ObjectCreationExpressionSyntax>()
            .Single(o => o.ArgumentList?.Arguments.Count == 0);
        var dp0007Diag = Diagnostic.Create(DiagnosticDescriptors.DP0007_AvoidDefaultConstructor, objCreation.GetLocation(), "ProbeVo");
        var unrelatedDiag = Diagnostic.Create(DiagnosticDescriptors.DP0008_ValueObjectRequiresInit, objCreation.GetLocation(), "X", "ProbeVo");
        var usageActions = new System.Collections.Generic.List<Microsoft.CodeAnalysis.CodeActions.CodeAction>();
        var usageCtx = new Microsoft.CodeAnalysis.CodeFixes.CodeFixContext(
            doc,
            dp0007Diag,
            (a, _) => usageActions.Add(a),
            System.Threading.CancellationToken.None);
        await new PrimitiveUsageCodeFixProvider().RegisterCodeFixesAsync(usageCtx);
        Assert.DoesNotContain(usageActions, a => a.EquivalenceKey == "DP0007_UseEmpty");
        Assert.Contains(usageActions, a => a.EquivalenceKey == "DP0007_UseCreateWithArg");

        var ignoredActions = new System.Collections.Generic.List<Microsoft.CodeAnalysis.CodeActions.CodeAction>();
        var unrelatedCtx = new Microsoft.CodeAnalysis.CodeFixes.CodeFixContext(
            doc,
            unrelatedDiag,
            (a, _) => ignoredActions.Add(a),
            System.Threading.CancellationToken.None);
        await new PrimitiveUsageCodeFixProvider().RegisterCodeFixesAsync(unrelatedCtx);
        Assert.Empty(ignoredActions);

        var structs = root.DescendantNodes().OfType<Microsoft.CodeAnalysis.CSharp.Syntax.RecordDeclarationSyntax>().ToList();
        var numStruct = structs.Single(s => s.Identifier.Text == "ProbeNum");
        var strIdStruct = structs.Single(s => s.Identifier.Text == "ProbeStrId");

        var numActions = new System.Collections.Generic.List<Microsoft.CodeAnalysis.CodeActions.CodeAction>();
        await new MissingValidationCodeFixProvider().RegisterCodeFixesAsync(
            new Microsoft.CodeAnalysis.CodeFixes.CodeFixContext(
                doc,
                Diagnostic.Create(DiagnosticDescriptors.DP0009_MissingValidation, numStruct.Identifier.GetLocation(), "ProbeNum"),
                (a, _) => numActions.Add(a),
                System.Threading.CancellationToken.None));
        Assert.Contains(numActions, a => a.Title == "Add [PrimitiveRange(0, int.MaxValue)] validation attribute");

        var strIdActions = new System.Collections.Generic.List<Microsoft.CodeAnalysis.CodeActions.CodeAction>();
        await new MissingValidationCodeFixProvider().RegisterCodeFixesAsync(
            new Microsoft.CodeAnalysis.CodeFixes.CodeFixContext(
                doc,
                Diagnostic.Create(DiagnosticDescriptors.DP0009_MissingValidation, strIdStruct.Identifier.GetLocation(), "ProbeStrId"),
                (a, _) => strIdActions.Add(a),
                System.Threading.CancellationToken.None));
        Assert.Contains(strIdActions, a => a.Title == "Add [MinLength(1)] validation attribute");
    }
}
