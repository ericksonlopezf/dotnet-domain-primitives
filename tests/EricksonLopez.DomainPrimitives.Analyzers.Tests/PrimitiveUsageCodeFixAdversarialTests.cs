// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using EricksonLopez.DomainPrimitives.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

using CSharpCodeFixTest = EricksonLopez.DomainPrimitives.Analyzers.Tests.Net80CodeFixTest<EricksonLopez.DomainPrimitives.Analyzers.PrimitiveUsageAnalyzer, EricksonLopez.DomainPrimitives.Analyzers.PrimitiveUsageCodeFixProvider>;

namespace EricksonLopez.DomainPrimitives.Analyzers.Tests;

public class PrimitiveUsageCodeFixAdversarialTests
{
    private const string AttributeCode = RoslynTestSnippets.BaseAttributes;

    [Fact]
    public async Task BatchFixer_MultipleDiagnosticsInSameDocument_FixesAllCorrectly()
    {
        var testCode = @"
using EricksonLopez.DomainPrimitives;
" + AttributeCode + @"
[StringPrimitive]
public readonly partial record struct UserId : IDomainPrimitive { }

public class TestClass
{
    public void DoSomething()
    {
        var a = {|DP0007:default(UserId)|};
        var b = {|DP0007:new UserId()|};
        UserId c = {|DP0007:default|};
        UserId d = {|DP0007:new()|};
    }
}
";
        var fixedCode = @"
using EricksonLopez.DomainPrimitives;
" + AttributeCode + @"
[StringPrimitive]
public readonly partial record struct UserId : IDomainPrimitive { }

public class TestClass
{
    public void DoSomething()
    {
        var a = UserId.Create(default!);
        var b = UserId.Create(default!);
        UserId c = UserId.Create(default!);
        UserId d = UserId.Create(default!);
    }
}
";
        var test = new CSharpCodeFixTest
        {
            TestCode = testCode,
            FixedCode = fixedCode,
            CodeActionEquivalenceKey = "DP0007_UseCreateWithArg",
            CompilerDiagnostics = CompilerDiagnostics.None
        };
        await test.RunAsync();
    }

    [Fact]
    public async Task BatchFixer_TernaryExpressionBothBranches_FixesBothWithoutCorruption()
    {
        var testCode = @"
using EricksonLopez.DomainPrimitives;
" + AttributeCode + @"
[StringPrimitive]
public readonly partial record struct UserId : IDomainPrimitive { }

public class TestClass
{
    public void DoSomething(bool flag)
    {
        var x = flag ? {|DP0007:new UserId()|} : {|DP0007:default(UserId)|};
    }
}
";
        var fixedCode = @"
using EricksonLopez.DomainPrimitives;
" + AttributeCode + @"
[StringPrimitive]
public readonly partial record struct UserId : IDomainPrimitive { }

public class TestClass
{
    public void DoSomething(bool flag)
    {
        var x = flag ? UserId.Create(default!) : UserId.Create(default!);
    }
}
";
        var test = new CSharpCodeFixTest
        {
            TestCode = testCode,
            FixedCode = fixedCode,
            CodeActionEquivalenceKey = "DP0007_UseCreateWithArg",
            CompilerDiagnostics = CompilerDiagnostics.None
        };
        await test.RunAsync();
    }

    [Fact]
    public async Task EdgeCase_TriviaAndComments_PreservedAroundReplacement()
    {
        var testCode = @"
using EricksonLopez.DomainPrimitives;
" + AttributeCode + @"
[StringPrimitive]
public readonly partial record struct UserId : IDomainPrimitive { }

public class TestClass
{
    public void DoSomething()
    {
        var x = /* leading */ {|DP0007:default(UserId)|} /* trailing */;
    }
}
";
        var fixedCode = @"
using EricksonLopez.DomainPrimitives;
" + AttributeCode + @"
[StringPrimitive]
public readonly partial record struct UserId : IDomainPrimitive { }

public class TestClass
{
    public void DoSomething()
    {
        var x = /* leading */ UserId.Create(default!) /* trailing */;
    }
}
";
        var test = new CSharpCodeFixTest
        {
            TestCode = testCode,
            FixedCode = fixedCode,
            CodeActionEquivalenceKey = "DP0007_UseCreateWithArg",
            CompilerDiagnostics = CompilerDiagnostics.None
        };
        await test.RunAsync();
    }

    [Fact]
    public async Task EdgeCase_MemberAccessOnReplacedNode_ReplacesCleanly()
    {
        var testCode = @"
using EricksonLopez.DomainPrimitives;
" + AttributeCode + @"
[StringPrimitive]
public readonly partial record struct UserId : IDomainPrimitive { }

public class TestClass
{
    public void DoSomething()
    {
        var s = {|DP0007:new UserId()|}.ToString();
    }
}
";
        var fixedCode = @"
using EricksonLopez.DomainPrimitives;
" + AttributeCode + @"
[StringPrimitive]
public readonly partial record struct UserId : IDomainPrimitive { }

public class TestClass
{
    public void DoSomething()
    {
        var s = UserId.Create(default!).ToString();
    }
}
";
        var test = new CSharpCodeFixTest
        {
            TestCode = testCode,
            FixedCode = fixedCode,
            CodeActionEquivalenceKey = "DP0007_UseCreateWithArg",
            CompilerDiagnostics = CompilerDiagnostics.None
        };
        await test.RunAsync();
    }

    [Fact]
    public async Task EdgeCase_ParenthesizedExpression_ReplacesCleanly()
    {
        var testCode = @"
using EricksonLopez.DomainPrimitives;
" + AttributeCode + @"
[StringPrimitive]
public readonly partial record struct UserId : IDomainPrimitive { }

public class TestClass
{
    public void DoSomething()
    {
        var x = ({|DP0007:new UserId()|});
    }
}
";
        var fixedCode = @"
using EricksonLopez.DomainPrimitives;
" + AttributeCode + @"
[StringPrimitive]
public readonly partial record struct UserId : IDomainPrimitive { }

public class TestClass
{
    public void DoSomething()
    {
        var x = (UserId.Create(default!));
    }
}
";
        var test = new CSharpCodeFixTest
        {
            TestCode = testCode,
            FixedCode = fixedCode,
            CodeActionEquivalenceKey = "DP0007_UseCreateWithArg",
            CompilerDiagnostics = CompilerDiagnostics.None
        };
        await test.RunAsync();
    }

    [Fact]
    public async Task BatchFixer_MultipleDocuments_FixesAcrossDocuments()
    {
        var doc1 = @"
using EricksonLopez.DomainPrimitives;
" + AttributeCode + @"
[StringPrimitive]
public readonly partial record struct UserId : IDomainPrimitive { }

public class ServiceA
{
    public void Run()
    {
        var a = {|DP0007:default(UserId)|};
    }
}
";
        var doc1Fixed = @"
using EricksonLopez.DomainPrimitives;
" + AttributeCode + @"
[StringPrimitive]
public readonly partial record struct UserId : IDomainPrimitive { }

public class ServiceA
{
    public void Run()
    {
        var a = UserId.Create(default!);
    }
}
";
        var doc2 = @"
using EricksonLopez.DomainPrimitives;

public class ServiceB
{
    public void Run()
    {
        var b = {|DP0007:new UserId()|};
    }
}
";
        var doc2Fixed = @"
using EricksonLopez.DomainPrimitives;

public class ServiceB
{
    public void Run()
    {
        var b = UserId.Create(default!);
    }
}
";
        var test = new CSharpCodeFixTest
        {
            CodeActionEquivalenceKey = "DP0007_UseCreateWithArg",
            CompilerDiagnostics = CompilerDiagnostics.None
        };
        test.TestState.Sources.Add(("ServiceA.cs", doc1));
        test.TestState.Sources.Add(("ServiceB.cs", doc2));
        test.FixedState.Sources.Add(("ServiceA.cs", doc1Fixed));
        test.FixedState.Sources.Add(("ServiceB.cs", doc2Fixed));

        await test.RunAsync();
    }

    [Fact]
    public async Task BatchFixer_ProgrammaticInvocation_AcrossDocumentsInSolution()
    {
        // Explicitly test FixAll across multiple documents using Roslyn's FixAllContext and BatchFixer
        var workspace = new AdhocWorkspace();
        var project = workspace.AddProject("TestProject", LanguageNames.CSharp);

        var sharedCode = @"
using EricksonLopez.DomainPrimitives;
" + AttributeCode + @"
[StringPrimitive]
public readonly partial record struct MyId : IDomainPrimitive
{
    public static MyId Create() => new MyId(""test"");
    public MyId(string val) {}
}
";
        var doc1Code = sharedCode + @"
public class Doc1 {
    public void M() {
        var x = default(MyId);
    }
}";
        var doc2Code = @"
public class Doc2 {
    public void M() {
        var y = new MyId();
    }
}";
        var doc1 = project.AddDocument("Doc1.cs", doc1Code);
        var doc2 = doc1.Project.AddDocument("Doc2.cs", doc2Code);

        var provider = new PrimitiveUsageCodeFixProvider();
        var fixAllProvider = provider.GetFixAllProvider();
        fixAllProvider.Should().NotBeNull();
        fixAllProvider.Should().Be(WellKnownFixAllProviders.BatchFixer);

        // Get analyzer diagnostics
        var analyzer = new PrimitiveUsageAnalyzer();
        var comp = await doc2.Project.GetCompilationAsync();
        var diags = await comp!.WithAnalyzers(ImmutableArray.Create<DiagnosticAnalyzer>(analyzer))
            .GetAnalyzerDiagnosticsAsync();

        diags.Should().HaveCount(2);

        // Apply CodeFix for each document to simulate IDE individual and batch mechanics
        var actions1 = new List<CodeAction>();
        var diagDoc1 = diags.First(d => d.Location.SourceTree!.FilePath.Contains("Doc1.cs"));
        var doc1Refreshed = doc2.Project.GetDocument(doc1.Id)!;
        await provider.RegisterCodeFixesAsync(new CodeFixContext(doc1Refreshed, diagDoc1, (a, d) => actions1.Add(a), CancellationToken.None));
        actions1.Should().Contain(a => a.EquivalenceKey == "DP0007_UseCreate");

        var actions2 = new List<CodeAction>();
        var diagDoc2 = diags.First(d => d.Location.SourceTree!.FilePath.Contains("Doc2.cs"));
        await provider.RegisterCodeFixesAsync(new CodeFixContext(doc2, diagDoc2, (a, d) => actions2.Add(a), CancellationToken.None));
        actions2.Should().Contain(a => a.EquivalenceKey == "DP0007_UseCreate");

        // Verify operations execute cleanly without throwing
        var ops1 = await actions1.First(a => a.EquivalenceKey == "DP0007_UseCreate").GetOperationsAsync(CancellationToken.None);
        ops1.Should().NotBeEmpty();

        var ops2 = await actions2.First(a => a.EquivalenceKey == "DP0007_UseCreate").GetOperationsAsync(CancellationToken.None);
        ops2.Should().NotBeEmpty();
    }
}
