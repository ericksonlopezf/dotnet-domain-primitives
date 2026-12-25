// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using EricksonLopez.DomainPrimitives.Analyzers;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

using CSharpAnalyzerTest = EricksonLopez.DomainPrimitives.Analyzers.Tests.Net80AnalyzerTest<EricksonLopez.DomainPrimitives.Analyzers.PrimitiveUsageAnalyzer>;

namespace EricksonLopez.DomainPrimitives.Analyzers.Tests;

public class DP0007Tests
{
    private const string AttributeCode = RoslynTestSnippets.BaseAttributes;

    [Fact]
    public async Task DP0007_DefaultExpression_TriggersDP0007()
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

        var test = new CSharpAnalyzerTest { TestCode = testCode };
        await test.RunAsync();
    }

    [Fact]
    public async Task DP0007_NewExpression_TriggersDP0007()
    {
        var testCode = @"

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

        var test = new CSharpAnalyzerTest { TestCode = testCode };
        await test.RunAsync();
    }

    [Fact]
    public async Task DP0007_ImplicitNewExpression_TriggersDP0007()
    {
        var testCode = @"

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

        var test = new CSharpAnalyzerTest { TestCode = testCode };
        await test.RunAsync();
    }
    [Fact]
    public async Task DP0007_DefaultLiteralExpression_TriggersDP0007()
    {
        var testCode = @"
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
        await new CSharpAnalyzerTest { TestCode = testCode }.RunAsync();
    }

    [Fact]
    public async Task DP0007_NewExpressionWithArgs_DoesNotTriggerDP0007()
    {
        var testCode = @"
" + AttributeCode + @"
[StringPrimitive]
public readonly partial record struct UserId : IDomainPrimitive 
{ 
    public UserId(string value) { }
}

public class TestClass
{
    public void DoSomething()
    {
        var x = new UserId(""test"");
        UserId y = new(""test"");
    }
}
";
        await new CSharpAnalyzerTest { TestCode = testCode }.RunAsync();
    }

    [Fact]
    public async Task DP0007_NonPrimitiveDefault_DoesNotTriggerDP0007()
    {
        var testCode = @"
public class TestClass
{
    public void DoSomething()
    {
        var x = default(int);
        int y = default;
    }
}
";
        await new CSharpAnalyzerTest { TestCode = testCode }.RunAsync();
    }
}





