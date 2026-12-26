// Copyright © Erickson Lopez. MIT License.
using System;
using AwesomeAssertions;
using EricksonLopez.DomainPrimitives.UnitTests.TestTypes;
using Xunit;

namespace EricksonLopez.DomainPrimitives.UnitTests;

public sealed class StrongIdUuidV7Tests
{
    [Fact]
    public void Create_WhenUuidVersionV7_ProducesRfc9562Version7AndVariant10xx()
    {
        var id = UuidV7StrongId.Create();
        id.IsDefault.Should().BeFalse();

        var formatted = id.Value.ToString("D");
        // xxxxxxxx-xxxx-7xxx-[89ab]xxx-xxxxxxxxxxxx
        formatted[14].Should().Be('7', "UUIDv7 must set the 4-bit version nibble at hex index 14 to 7");
        "89abAB".Should().Contain(formatted[19].ToString(), "UUIDv7 must set RFC 9562 variant 10xx at hex index 19");
    }

    [Fact]
    public void CreateWithTimestamp_WhenIncreasingTimestamps_MaintainsMonotonicOrdering()
    {
        var t1 = new DateTimeOffset(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);
        var t2 = t1.AddMilliseconds(1);
        var t3 = t1.AddSeconds(10);

        var id1 = UuidV7StrongId.Create(t1);
        var id2 = UuidV7StrongId.Create(t2);
        var id3 = UuidV7StrongId.Create(t3);

        (id1 < id2).Should().BeTrue();
        (id2 < id3).Should().BeTrue();
        id1.CompareTo(id2).Should().BeLessThan(0);
        id2.CompareTo(id3).Should().BeLessThan(0);

        // First 12 hex digits encode the 48-bit big-endian Unix millisecond timestamp
        long expectedMs = t1.ToUnixTimeMilliseconds();
        string expectedPrefix = expectedMs.ToString("x12");
        string actualCompact = id1.Value.ToString("N");
        actualCompact[..12].Should().BeEquivalentTo(expectedPrefix);
        actualCompact[12].Should().Be('7');
    }

    [Fact]
    public void CreateWithTimestamp_BeforeUnixEpoch_ThrowsArgumentOutOfRangeException()
    {
        var beforeEpoch = new DateTimeOffset(1969, 12, 31, 23, 59, 59, TimeSpan.Zero);
        Action act = () => UuidV7StrongId.Create(beforeEpoch);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }
}
