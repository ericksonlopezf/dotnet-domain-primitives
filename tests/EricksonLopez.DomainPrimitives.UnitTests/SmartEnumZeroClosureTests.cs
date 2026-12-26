// Copyright © Erickson Lopez. MIT License.
using System;
using AwesomeAssertions;
using EricksonLopez.DomainPrimitives.UnitTests.TestTypes;
using Xunit;

namespace EricksonLopez.DomainPrimitives.UnitTests;

public sealed class SmartEnumZeroClosureTests
{
    private static int InvokeMatchWithState(TestOrderStatus status, int state)
        => status.Match(
            state,
            static s => s + 1,
            static s => s * 2,
            static s => s * 3);

    private static int InvokeMapWithState(TestOrderStatus status, int state)
        => status.Map(
            state,
            static (m, s) => m.Value + s,
            static (m, s) => m.Value + (s * 2),
            static (m, s) => m.Value + (s * 3));

    private static void InvokeSwitchWithState(TestOrderStatus status, int[] sink)
        => status.Switch(
            sink,
            static b => b[0] = 11,
            static b => b[0] = 22,
            static b => b[0] = 33);

    [Fact]
    public void Match_WithTStateAndStaticLambdas_ReturnsExpectedResultAndAllocatesZeroBytes()
    {
        var status = TestOrderStatus.Processing;

        // Warm up Roslyn's per-call-site static delegate cache
        _ = InvokeMatchWithState(status, 10);

        long before = GC.GetAllocatedBytesForCurrentThread();
        int computed = 0;
        for (int i = 0; i < 1000; i++)
        {
            computed = InvokeMatchWithState(status, 21);
        }
        long after = GC.GetAllocatedBytesForCurrentThread();

        computed.Should().Be(42);
        (after - before).Should().Be(0L, "1,000 invocations of static lambdas with TState must allocate 0 bytes");
    }

    [Fact]
    public void Map_WithTStateAndStaticLambdas_PassesMemberAndStateWithZeroAllocations()
    {
        var status = TestOrderStatus.Completed;

        // Warm up Roslyn's per-call-site static delegate cache
        _ = InvokeMapWithState(status, 100);

        long before = GC.GetAllocatedBytesForCurrentThread();
        int computed = 0;
        for (int i = 0; i < 1000; i++)
        {
            computed = InvokeMapWithState(status, 100);
        }
        long after = GC.GetAllocatedBytesForCurrentThread();

        computed.Should().Be(status.Value + 300);
        (after - before).Should().Be(0L, "1,000 invocations of static lambdas with TState on Map must allocate 0 bytes");
    }

    [Fact]
    public void Switch_WithTStateAndStaticLambdas_ExecutesMatchingBranchWithZeroAllocations()
    {
        var box = new int[1];
        var status = TestOrderStatus.Pending;

        // Warm up Roslyn's per-call-site static delegate cache
        InvokeSwitchWithState(status, box);
        box[0] = 0;

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++)
        {
            InvokeSwitchWithState(status, box);
        }
        long after = GC.GetAllocatedBytesForCurrentThread();

        box[0].Should().Be(11);
        (after - before).Should().Be(0L, "1,000 invocations of static lambdas with TState on Switch must allocate 0 bytes");
    }

    [Fact]
    public void TStateOverloads_OnDefaultInstanceOrNullDelegate_ThrowExpectedExceptions()
    {
        var def = default(TestOrderStatus);

        Action matchDefault = () => def.Match(1, static x => x, static x => x, static x => x);
        matchDefault.Should().Throw<InvalidOperationException>();

        Action mapDefault = () => def.Map(1, static (_, x) => x, static (_, x) => x, static (_, x) => x);
        mapDefault.Should().Throw<InvalidOperationException>();

        Action switchDefault = () => def.Switch(1, static _ => { }, static _ => { }, static _ => { });
        switchDefault.Should().Throw<InvalidOperationException>();

        var valid = TestOrderStatus.Pending;
        Action nullHandler = () => valid.Match<int, int>(1, null!, static x => x, static x => x);
        nullHandler.Should().Throw<ArgumentNullException>();
    }
}
