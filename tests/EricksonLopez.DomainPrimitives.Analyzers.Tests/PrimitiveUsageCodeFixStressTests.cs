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

public class PrimitiveUsageCodeFixStressTests
{
    private const string AttributeCode = RoslynTestSnippets.BaseAttributes;

    [Fact]
    public async Task EdgeCase_MethodArgumentAndPropertyInitializer_ReplacesCleanly()
    {
        var testCode = @"
using EricksonLopez.DomainPrimitives;
" + AttributeCode + @"
[StringPrimitive]
public readonly partial record struct UserId : IDomainPrimitive { }

public class TestClass
{
    public UserId InitialId { get; set; } = {|DP0007:new UserId()|};

    public void Consume(UserId id) { }

    public void DoSomething()
    {
        Consume({|DP0007:default(UserId)|});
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
    public UserId InitialId { get; set; } = UserId.Create(default!);

    public void Consume(UserId id) { }

    public void DoSomething()
    {
        Consume(UserId.Create(default!));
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
    public async Task EdgeCase_SwitchExpressionAndLambda_ReplacesCleanly()
    {
        var testCode = @"
using System;
using EricksonLopez.DomainPrimitives;
" + AttributeCode + @"
[StringPrimitive]
public readonly partial record struct UserId : IDomainPrimitive { }

public class TestClass
{
    public UserId Evaluate(int mode) => mode switch
    {
        1 => {|DP0007:new UserId()|},
        _ => {|DP0007:default(UserId)|}
    };

    public void LambdaTest()
    {
        Func<UserId> f = () => {|DP0007:new UserId()|};
    }
}
";
        var fixedCode = @"
using System;
using EricksonLopez.DomainPrimitives;
" + AttributeCode + @"
[StringPrimitive]
public readonly partial record struct UserId : IDomainPrimitive { }

public class TestClass
{
    public UserId Evaluate(int mode) => mode switch
    {
        1 => UserId.Create(default!),
        _ => UserId.Create(default!)
    };

    public void LambdaTest()
    {
        Func<UserId> f = () => UserId.Create(default!);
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
    public async Task EdgeCase_SameLineMultipleDiagnosticsInCall_ReplacesBothWithoutOverlapCorruption()
    {
        var testCode = @"
using EricksonLopez.DomainPrimitives;
" + AttributeCode + @"
[StringPrimitive]
public readonly partial record struct UserId : IDomainPrimitive { }

public class TestClass
{
    public void Compare(UserId left, UserId right) { }

    public void Run()
    {
        Compare({|DP0007:new UserId()|}, {|DP0007:default(UserId)|});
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
    public void Compare(UserId left, UserId right) { }

    public void Run()
    {
        Compare(UserId.Create(default!), UserId.Create(default!));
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
    public async Task BatchFixer_TypeWithBothCreateAndEmpty_BatchFixesWithEmptySentinel()
    {
        var testCode = @"
using System;
using EricksonLopez.DomainPrimitives;
" + AttributeCode + @"
[StringPrimitive]
public readonly partial record struct SentinelId : IDomainPrimitive
{
    public static SentinelId Create() => new SentinelId(""created"");
    public static SentinelId Empty => new SentinelId(""empty"");
    public SentinelId(string val) {}
}

public class TestClass
{
    public void Run()
    {
        var a = {|DP0007:default(SentinelId)|};
        var b = {|DP0007:new SentinelId()|};
    }
}
";
        var fixedCode = @"
using System;
using EricksonLopez.DomainPrimitives;
" + AttributeCode + @"
[StringPrimitive]
public readonly partial record struct SentinelId : IDomainPrimitive
{
    public static SentinelId Create() => new SentinelId(""created"");
    public static SentinelId Empty => new SentinelId(""empty"");
    public SentinelId(string val) {}
}

public class TestClass
{
    public void Run()
    {
        var a = SentinelId.Empty;
        var b = SentinelId.Empty;
    }
}
";
        var test = new CSharpCodeFixTest
        {
            TestCode = testCode,
            FixedCode = fixedCode,
            CodeActionEquivalenceKey = "DP0007_UseEmpty",
            CompilerDiagnostics = CompilerDiagnostics.None
        };
        await test.RunAsync();
    }

    [Fact]
    public async Task BatchFixer_MultipleDocuments_BatchFixesWithParameterlessCreate()
    {
        var doc1 = @"
using System;
using EricksonLopez.DomainPrimitives;
" + AttributeCode + @"
[StrongId<Guid>]
public readonly partial record struct OrderId : IDomainPrimitive
{
    public static OrderId Create() => new OrderId(Guid.Empty);
    public OrderId(Guid id) {}
}

public class OrderHandler
{
    public void Process()
    {
        var x = {|DP0007:new OrderId()|};
    }
}
";
        var doc1Fixed = @"
using System;
using EricksonLopez.DomainPrimitives;
" + AttributeCode + @"
[StrongId<Guid>]
public readonly partial record struct OrderId : IDomainPrimitive
{
    public static OrderId Create() => new OrderId(Guid.Empty);
    public OrderId(Guid id) {}
}

public class OrderHandler
{
    public void Process()
    {
        var x = OrderId.Create();
    }
}
";
        var doc2 = @"
using System;
using EricksonLopez.DomainPrimitives;

public class OrderAudit
{
    public void Log()
    {
        var auditId = {|DP0007:default(OrderId)|};
    }
}
";
        var doc2Fixed = @"
using System;
using EricksonLopez.DomainPrimitives;

public class OrderAudit
{
    public void Log()
    {
        var auditId = OrderId.Create();
    }
}
";
        var test = new CSharpCodeFixTest
        {
            CodeActionEquivalenceKey = "DP0007_UseCreate",
            CompilerDiagnostics = CompilerDiagnostics.None
        };
        test.TestState.Sources.Add(("OrderHandler.cs", doc1));
        test.TestState.Sources.Add(("OrderAudit.cs", doc2));
        test.FixedState.Sources.Add(("OrderHandler.cs", doc1Fixed));
        test.FixedState.Sources.Add(("OrderAudit.cs", doc2Fixed));

        await test.RunAsync();
    }

    [Fact]
    public async Task EdgeCase_TupleDeconstructionAndArray_ReplacesCleanly()
    {
        var testCode = @"
using EricksonLopez.DomainPrimitives;
" + AttributeCode + @"
[StringPrimitive]
public readonly partial record struct UserId : IDomainPrimitive { }

public class TestClass
{
    public void Run()
    {
        var pair = ({|DP0007:new UserId()|}, 42);
        var arr = new UserId[] { {|DP0007:default(UserId)|} };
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
    public void Run()
    {
        var pair = (UserId.Create(default!), 42);
        var arr = new UserId[] { UserId.Create(default!) };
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
    public async Task EdgeCase_NullCoalescingAndExpressionBodies_ReplacesCleanly()
    {
        var testCode = @"
using EricksonLopez.DomainPrimitives;
" + AttributeCode + @"
[StringPrimitive]
public readonly partial record struct UserId : IDomainPrimitive { }

public class TestClass
{
    public UserId Prop => {|DP0007:default(UserId)|};
    public UserId GetId() => {|DP0007:new UserId()|};

    public UserId Coalesce(UserId? maybeId)
    {
        return maybeId ?? {|DP0007:default|};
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
    public UserId Prop => UserId.Create(default!);
    public UserId GetId() => UserId.Create(default!);

    public UserId Coalesce(UserId? maybeId)
    {
        return maybeId ?? UserId.Create(default!);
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
    public async Task EdgeCase_OptionalParameterDefault_ReplacesCleanly()
    {
        var testCode = @"
using EricksonLopez.DomainPrimitives;
" + AttributeCode + @"
[StringPrimitive]
public readonly partial record struct UserId : IDomainPrimitive { }

public class TestClass
{
    public void DoSomething(UserId id = {|DP0007:default|})
    {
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
    public void DoSomething(UserId id = UserId.Create(default!))
    {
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
}
