// Copyright © Erickson Lopez. MIT License.
using EricksonLopez.DomainPrimitives;

namespace EricksonLopez.DomainPrimitives.AotSmokeTest;

[SmartEnum<int>]
public readonly partial record struct AotPriority
{
    public static readonly AotPriority Low = new(1, nameof(Low));
    public static readonly AotPriority Medium = new(2, nameof(Medium));
    public static readonly AotPriority High = new(3, nameof(High));
}
