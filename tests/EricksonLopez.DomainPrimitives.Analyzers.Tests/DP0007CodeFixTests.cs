// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading.Tasks;
using EricksonLopez.DomainPrimitives.Analyzers;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

using CSharpCodeFixTest = EricksonLopez.DomainPrimitives.Analyzers.Tests.Net80CodeFixTest<EricksonLopez.DomainPrimitives.Analyzers.PrimitiveUsageAnalyzer, EricksonLopez.DomainPrimitives.Analyzers.PrimitiveUsageCodeFixProvider>;

namespace EricksonLopez.DomainPrimitives.Analyzers.Tests;

public class DP0007CodeFixTests
{
    private const string AttributeCode = RoslynTestSnippets.BaseAttributes;

    [Fact]
    public async Task FixDefaultExpression_AppliesCodeFix_CreateWithArg()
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
        var x = {|DP0007:default(UserId)|};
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
        var x = UserId.Create(default!);
    }
}
";
        var test = new CSharpCodeFixTest
        {
            TestCode = testCode,
            FixedCode = fixedCode,
            CompilerDiagnostics = CompilerDiagnostics.None
        };
        await test.RunAsync();
    }

    [Fact]
    public async Task FixNewExpression_AppliesCodeFix_CreateWithArg()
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
        var x = {|DP0007:new UserId()|};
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
        var x = UserId.Create(default!);
    }
}
";
        var test = new CSharpCodeFixTest
        {
            TestCode = testCode,
            FixedCode = fixedCode,
            CompilerDiagnostics = CompilerDiagnostics.None
        };
        await test.RunAsync();
    }

    [Fact]
    public async Task FixImplicitNewExpression_AppliesCodeFix_CreateWithArg()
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
        UserId x = {|DP0007:new()|};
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
        UserId x = UserId.Create(default!);
    }
}
";
        var test = new CSharpCodeFixTest
        {
            TestCode = testCode,
            FixedCode = fixedCode,
            CompilerDiagnostics = CompilerDiagnostics.None
        };
        await test.RunAsync();
    }

    [Fact]
    public async Task FixDefaultLiteralExpression_AppliesCodeFix_CreateWithArg()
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
        UserId x = {|DP0007:default|};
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
        UserId x = UserId.Create(default!);
    }
}
";
        var test = new CSharpCodeFixTest
        {
            TestCode = testCode,
            FixedCode = fixedCode,
            CompilerDiagnostics = CompilerDiagnostics.None
        };
        await test.RunAsync();
    }

    [Fact]
    public async Task FixGuidStrongId_ParameterlessCreate_AppliesCodeFix()
    {
        var testCode = @"
using System;
using EricksonLopez.DomainPrimitives;
" + AttributeCode + @"
[StrongId<Guid>]
public readonly partial record struct OrderId : IDomainPrimitive
{
    public static OrderId Create() => new OrderId(Guid.Empty);
    public OrderId(Guid id) {}
}

public class TestClass
{
    public void DoSomething()
    {
        var x = {|DP0007:default(OrderId)|};
    }
}
";
        var fixedCode = @"
using System;
using EricksonLopez.DomainPrimitives;
" + AttributeCode + @"
[StrongId<Guid>]
public readonly partial record struct OrderId : IDomainPrimitive
{
    public static OrderId Create() => new OrderId(Guid.Empty);
    public OrderId(Guid id) {}
}

public class TestClass
{
    public void DoSomething()
    {
        var x = OrderId.Create();
    }
}
";
        var test = new CSharpCodeFixTest
        {
            TestCode = testCode,
            FixedCode = fixedCode,
            CodeActionEquivalenceKey = "DP0007_UseCreate",
            CompilerDiagnostics = CompilerDiagnostics.None
        };
        await test.RunAsync();
    }

    [Fact]
    public async Task FixTypeWithEmptySentinel_AppliesCodeFix_UseEmpty()
    {
        var testCode = @"
using System;
using EricksonLopez.DomainPrimitives;
" + AttributeCode + @"
[StringPrimitive]
public readonly partial record struct OrderId : IDomainPrimitive
{
    public static OrderId Empty => new OrderId(""empty"");
    public OrderId(string val) {}
}

public class TestClass
{
    public void DoSomething()
    {
        var x = {|DP0007:default(OrderId)|};
    }
}
";
        var fixedCode = @"
using System;
using EricksonLopez.DomainPrimitives;
" + AttributeCode + @"
[StringPrimitive]
public readonly partial record struct OrderId : IDomainPrimitive
{
    public static OrderId Empty => new OrderId(""empty"");
    public OrderId(string val) {}
}

public class TestClass
{
    public void DoSomething()
    {
        var x = OrderId.Empty;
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
}
